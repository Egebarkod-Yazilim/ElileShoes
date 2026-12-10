using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.BankTransfer.Models;

public record ConfigurationModel : BaseNopModel, ILocalizedModel<ConfigurationModel.ConfigurationLocalizedModel>
{
    public ConfigurationModel()
    {
        Locales = new List<ConfigurationLocalizedModel>();
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugins.Payments.BankTransfer.DescriptionText")]
    public string DescriptionText { get; set; }
    public bool DescriptionText_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.BankTransfer.BankName")]
    public string BankName { get; set; }
    public bool BankName_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.BankTransfer.AccountHolder")]
    public string AccountHolder { get; set; }
    public bool AccountHolder_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.BankTransfer.Iban")]
    public string Iban { get; set; }
    public bool Iban_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.BankTransfer.BranchCode")]
    public string BranchCode { get; set; }
    public bool BranchCode_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.BankTransfer.AdditionalFee")]
    public decimal AdditionalFee { get; set; }
    public bool AdditionalFee_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.BankTransfer.AdditionalFeePercentage")]
    public bool AdditionalFeePercentage { get; set; }
    public bool AdditionalFeePercentage_OverrideForStore { get; set; }

    public IList<ConfigurationLocalizedModel> Locales { get; set; }

    #region Nested class

    public class ConfigurationLocalizedModel : ILocalizedLocaleModel
    {
        public int LanguageId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.BankTransfer.DescriptionText")]
        public string DescriptionText { get; set; }
    }

    #endregion
}
