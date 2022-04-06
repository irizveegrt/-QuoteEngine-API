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
        ManualReviewNeeded=28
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
        ErrorCMS,
    }
    public enum ProcessStatus
    {
        Initiated = 1,
        Submitted,
        Completed,
        Error

    }


}
