using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    public enum QuoteLevelStatus
    {
        Initiated,
        AddressStdPending,
        AddressStdComplete,
        ReadyForPrequalification,
        PendingPrequalification,
        PrequalificationComplete,
        ProductAndPricingPending,
        CompletedPricing,
        ManualReviewNeeded,
        InitiatedFailed,
        SentToA3        
    }
    public enum QuoteDetailStatus
    {
        Initiated = 9,
        AddressStdPending,
        AddressStdSuccess,
        InvalidAddress,
        AddressStdError,
        PendingRFQ,
        PendingGetQuoteDetails,
        RFQFail,
        RFQTimeout,
        GetQuoteDetailsFail,
        GetQuoteDetailsTimeout,
        ProductandPricingPending,
        CompletedPIM,
        CompletedCMS,
        NoCarrierFound,
        NoPIMProductFound,
        NoCMSCostFound,
        ErrorPIM,
        ErrorCMS,
        PendingNetworkIntelligence,
        PendingBuildingSilver,
        NetworkIntelligenceTimeOut,
        BuildingSilverTimeOut,
        NoProviderMappingFound,
        FootprintFailed,
        PendingDirectCarrier,
        NoQuoteFound,
        FailedNetworkIntelligence,
        FailedBuildingSilver,
        FailedNoAddressNetworkIntelligence,
        NoRecordFound, // used :  BS
        NoEbondedCarrierFound,
        PendingNPANXX,
        SaveInternalPOTSResponse,
        PotsValidationError,
        FootprintFailedPots,
        EbondedCarrierFailed,
        RFQUnavailable,
        LocationOutsideUSA,
        NotGridEligibleLocation,
        MasterStreamInvalidInput,
        MasterStreamAPICallsExhausted,
        UnhandledException,
        NotVOCEligibleLocation,
    }
    public enum ProcessStatus
    {
        Initiated = 1,
        Submitted,
        Completed,
        Error

    }


}
