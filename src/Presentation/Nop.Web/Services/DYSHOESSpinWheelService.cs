using System.Globalization;
using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Discounts;
using Nop.Data;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Discounts;

namespace Nop.Web.Services;

public interface IDYSHOESSpinWheelService
{
    Task<bool> PreparePopupAsync();

    Task<SpinWheelResult> SpinAsync(string fullName, string phone, bool marketingConsent, bool kvkkAccepted);
}

public sealed class SpinWheelResult
{
    public bool Success { get; init; }

    public bool AlreadyClaimed { get; init; }

    public string Message { get; init; }

    public int SliceIndex { get; init; }

    public string Label { get; init; }
}

/// <summary>
/// Picks a wheel prize on the server and applies it as an order-total coupon.
/// Higher rewards use lower weights. There is no 15% slice.
/// </summary>
public class DYSHOESSpinWheelService : IDYSHOESSpinWheelService
{
    public const string CouponPrefix = "dyshoes-cark-";

    const string PrizeAttribute = "DYSHOES.SpinWheel.Prize";
    const string CouponAttribute = "DYSHOES.SpinWheel.Coupon";
    const string NameAttribute = "DYSHOES.SpinWheel.FullName";
    const string PhoneAttribute = "DYSHOES.SpinWheel.Phone";
    const string ClaimAttribute = "DYSHOES.SpinWheel.Claim";
    const string MarketingAttribute = "DYSHOES.SpinWheel.Marketing";
    const string AlreadyClaimedMessage = "Bu kampanyadan yararlandınız.";

    static readonly SemaphoreSlim DiscountGate = new(1, 1);
    static readonly SemaphoreSlim ClaimGate = new(1, 1);

    /// <summary>
    /// Weights sum to 100: 100 TL 52, %5 24, 150 TL 18, %10 6.
    /// </summary>
    public static readonly SpinPrize[] Prizes =
    [
        new("tl100", "100 TL indirim", false, 100m, 52, CouponPrefix + "100"),
        new("p5", "%5 indirim", true, 5m, 24, CouponPrefix + "5"),
        new("tl150", "150 TL indirim", false, 150m, 18, CouponPrefix + "150"),
        new("p10", "%10 indirim", true, 10m, 6, CouponPrefix + "10")
    ];

    /// <summary>
    /// Clockwise from the top. Repeated prizes are visual only; odds come from <see cref="Prizes"/>.
    /// </summary>
    public static readonly string[] SliceKeys = ["tl100", "p5", "tl100", "tl150", "tl100", "p5", "tl100", "p10", "tl150", "tl100"];

    readonly IWorkContext _workContext;
    readonly ICustomerService _customerService;
    readonly IDiscountService _discountService;
    readonly IGenericAttributeService _genericAttributeService;
    readonly IRepository<GenericAttribute> _genericAttributeRepository;

    public DYSHOESSpinWheelService(
        IWorkContext workContext,
        ICustomerService customerService,
        IDiscountService discountService,
        IGenericAttributeService genericAttributeService,
        IRepository<GenericAttribute> genericAttributeRepository)
    {
        _workContext = workContext;
        _customerService = customerService;
        _discountService = discountService;
        _genericAttributeService = genericAttributeService;
        _genericAttributeRepository = genericAttributeRepository;
    }

    public async Task<bool> PreparePopupAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null)
            return false;

        var prizeKey = await _genericAttributeService.GetAttributeAsync<string>(customer, PrizeAttribute);
        var coupon = await _genericAttributeService.GetAttributeAsync<string>(customer, CouponAttribute);
        var applied = await _customerService.ParseAppliedDiscountCouponCodesAsync(customer);
        var appliedWheel = applied.FirstOrDefault(code => code.StartsWith(CouponPrefix, StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrEmpty(prizeKey) && !string.IsNullOrEmpty(appliedWheel))
        {
            var known = Prizes.FirstOrDefault(prize => prize.CouponCode.Equals(appliedWheel, StringComparison.OrdinalIgnoreCase));
            if (known != null)
            {
                prizeKey = known.Key;
                coupon = known.CouponCode;
                await _genericAttributeService.SaveAttributeAsync(customer, PrizeAttribute, prizeKey);
                await _genericAttributeService.SaveAttributeAsync(customer, CouponAttribute, coupon);
            }
        }

        if (string.IsNullOrEmpty(prizeKey))
            return true;

        var prize = Prizes.FirstOrDefault(item => item.Key == prizeKey) ?? Prizes[0];
        coupon = string.IsNullOrEmpty(coupon) ? prize.CouponCode : coupon;
        var couponMissing = applied.All(code => !code.Equals(coupon, StringComparison.OrdinalIgnoreCase));
        if (couponMissing)
        {
            await EnsureDiscountAsync(prize);
            await ReplaceWheelCouponAsync(customer, coupon);
        }

        return false;
    }

    public async Task<SpinWheelResult> SpinAsync(string fullName, string phone, bool marketingConsent, bool kvkkAccepted)
    {
        if (!kvkkAccepted)
            return Fail("KVKK aydınlatma metnini onaylamanız gerekiyor.");

        fullName = (fullName ?? string.Empty).Trim();
        var nameParts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (nameParts.Length < 2 || fullName.Length > 80)
            return Fail("Ad ve soyad girin.");

        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.StartsWith("90", StringComparison.Ordinal))
            digits = digits[2..];
        if (digits.StartsWith('0'))
            digits = digits[1..];
        if (digits.Length != 10 || digits[0] != '5')
            return Fail("Geçerli bir cep telefonu girin.");

        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null)
            return Fail("Oturum bulunamadı. Sayfayı yenileyip tekrar deneyin.");

        if (!await PreparePopupAsync())
            return AlreadyClaimed("Bu kampanyadan yararlandınız. İndiriminiz sepette duruyor.");

        var normalizedName = NormalizeName(fullName);
        var claim = normalizedName + "|" + digits;

        await ClaimGate.WaitAsync();
        SpinPrize prize;
        int sliceIndex;
        try
        {
            if (await IsClaimedBySomeoneElseAsync(customer, claim, digits))
                return AlreadyClaimed(AlreadyClaimedMessage);

            prize = PickPrize();
            sliceIndex = PickSliceIndex(prize.Key);
            await EnsureDiscountAsync(prize);
            await ReplaceWheelCouponAsync(customer, prize.CouponCode);

            await _genericAttributeService.SaveAttributeAsync(customer, PrizeAttribute, prize.Key);
            await _genericAttributeService.SaveAttributeAsync(customer, CouponAttribute, prize.CouponCode);
            await _genericAttributeService.SaveAttributeAsync(customer, NameAttribute, fullName);
            await _genericAttributeService.SaveAttributeAsync(customer, PhoneAttribute, digits);
            await _genericAttributeService.SaveAttributeAsync(customer, ClaimAttribute, claim);
            await _genericAttributeService.SaveAttributeAsync(customer, MarketingAttribute, marketingConsent);
        }
        finally
        {
            ClaimGate.Release();
        }

        return new SpinWheelResult
        {
            Success = true,
            SliceIndex = sliceIndex,
            Label = prize.Label,
            Message = $"Tebrikler! {prize.Label} kazandınız. İndirim sepetinize uygulandı."
        };
    }

    public static SpinPrize PickPrize(int? roll = null)
    {
        var total = Prizes.Sum(prize => prize.Weight);
        var cursor = roll ?? Random.Shared.Next(total);
        if (cursor < 0)
            cursor = 0;
        foreach (var prize in Prizes)
        {
            if (cursor < prize.Weight)
                return prize;
            cursor -= prize.Weight;
        }

        return Prizes[0];
    }

    public static int PickSliceIndex(string prizeKey)
    {
        var matches = new List<int>();
        for (var i = 0; i < SliceKeys.Length; i++)
        {
            if (SliceKeys[i] == prizeKey)
                matches.Add(i);
        }

        if (matches.Count == 0)
            return 0;

        return matches[Random.Shared.Next(matches.Count)];
    }

    async Task ReplaceWheelCouponAsync(Customer customer, string couponCode)
    {
        var applied = await _customerService.ParseAppliedDiscountCouponCodesAsync(customer);
        foreach (var code in applied)
        {
            if (code.StartsWith(CouponPrefix, StringComparison.OrdinalIgnoreCase) &&
                !code.Equals(couponCode, StringComparison.OrdinalIgnoreCase))
                await _customerService.RemoveDiscountCouponCodeAsync(customer, code);
        }

        await _customerService.ApplyDiscountCouponCodeAsync(customer, couponCode);
    }

    async Task EnsureDiscountAsync(SpinPrize prize)
    {
        await DiscountGate.WaitAsync();
        try
        {
            var existing = (await _discountService.GetAllDiscountsAsync(
                DiscountType.AssignedToOrderTotal,
                prize.CouponCode,
                showHidden: true,
                isActive: null)).FirstOrDefault();

            if (existing != null)
            {
                if (!existing.IsActive || !existing.RequiresCouponCode)
                {
                    existing.IsActive = true;
                    existing.RequiresCouponCode = true;
                    existing.CouponCode = prize.CouponCode;
                    await _discountService.UpdateDiscountAsync(existing);
                }

                return;
            }

            await _discountService.InsertDiscountAsync(new Discount
            {
                Name = $"DYSHOES Çark · {prize.Label}",
                AdminComment = "İndirim çarkı. Müşteri çevirince kupon otomatik uygulanır.",
                DiscountType = DiscountType.AssignedToOrderTotal,
                UsePercentage = prize.UsePercentage,
                DiscountPercentage = prize.UsePercentage ? prize.Value : 0,
                DiscountAmount = prize.UsePercentage ? 0 : prize.Value,
                RequiresCouponCode = true,
                CouponCode = prize.CouponCode,
                IsCumulative = false,
                DiscountLimitation = DiscountLimitationType.Unlimited,
                LimitationTimes = 0,
                IsActive = true
            });
        }
        finally
        {
            DiscountGate.Release();
        }
    }

    async Task<bool> IsClaimedBySomeoneElseAsync(Customer customer, string claim, string phone)
    {
        var claims = await _genericAttributeRepository.GetAllAsync(query =>
            query.Where(attribute => attribute.Key == ClaimAttribute && attribute.Value == claim && attribute.EntityId != customer.Id));
        if (claims.Any())
            return true;

        var phones = await _genericAttributeRepository.GetAllAsync(query =>
            query.Where(attribute => attribute.Key == PhoneAttribute && attribute.Value == phone && attribute.EntityId != customer.Id));
        return phones.Any();
    }

    static string NormalizeName(string fullName)
    {
        var parts = (fullName ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts).ToLower(new CultureInfo("tr-TR"));
    }

    static SpinWheelResult Fail(string message)
    {
        return new SpinWheelResult { Success = false, Message = message };
    }

    static SpinWheelResult AlreadyClaimed(string message)
    {
        return new SpinWheelResult { Success = false, AlreadyClaimed = true, Message = message };
    }
}

public sealed record SpinPrize(string Key, string Label, bool UsePercentage, decimal Value, int Weight, string CouponCode);
