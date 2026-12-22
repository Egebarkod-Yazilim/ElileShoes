using Nop.Core;
using Nop.Services.Configuration;

namespace Nop.Plugin.Payments.BankTransfer.Components;

// Keep the old component name available for existing theme overrides.
public class BankTransferViewComponent(ISettingService settingService, IStoreContext storeContext)
    : BankTransferPaymentInfoViewComponent(settingService, storeContext);
