using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    public enum QuoteLevelStatus
    {
        Initiated = 1,
        AddressStdPending,
        AddressStdComplete,
        ReadyForPrequalification,
        PendingPrequalification,
        PrequalificationComplete,
        ProductAndPricingPending,
        CompletedPricing,
        ManualReviewNeeded=28,
        InitiatedFailed
    }
    public enum QuoteDetailStatus { 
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
        NoPIMProductFound,
        NoCMSPriceFound,
        ErrorPIM,
        ErrorCMS=26,
        PendingNetworkIntelligence=29,
        PendingBuildingSilver=30,
        FootprintFailed=31,
        PendingDirectCarrier=32,
        NoQuoteFound = 33,
        FailedNetworkIntelligence,
        FailedBuildingSilver,
<<<<<<< HEAD
        NoRecordFound,
        FailedDirectCarrier,
        PassedDirectCarrier

=======
        NoRecordFound, // used :  BS
        NoEbondedCarrierFound
>>>>>>> origin/SIT
    }
    public enum ProcessStatus
    {
        Initiated = 1,
        Submitted,
        Completed,
        Error

    }


}
