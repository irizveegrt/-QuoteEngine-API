using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    /// <summary>
    /// Enum representing the various statuses a quote can have at a high level.
    /// </summary>
    public enum QuoteLevelStatus
    {
        /// <summary>
        /// Quote has been initiated.
        /// </summary>
        Initiated,

        /// <summary>
        /// Address standardization is pending.
        /// </summary>
        AddressStdPending,

        /// <summary>
        /// Address standardization is complete.
        /// </summary>
        AddressStdComplete,

        /// <summary>
        /// Quote is ready for prequalification.
        /// </summary>
        ReadyForPrequalification,

        /// <summary>
        /// Prequalification is pending.
        /// </summary>
        PendingPrequalification,

        /// <summary>
        /// Prequalification is complete.
        /// </summary>
        PrequalificationComplete,

        /// <summary>
        /// Product and pricing information is pending.
        /// </summary>
        ProductAndPricingPending,

        /// <summary>
        /// Pricing has been completed.
        /// </summary>
        CompletedPricing,

        /// <summary>
        /// Manual review is needed.
        /// </summary>
        ManualReviewNeeded,

        /// <summary>
        /// Quote initiation failed.
        /// </summary>
        InitiatedFailed,

        /// <summary>
        /// Quote has been sent to A3/Salesforce.
        /// </summary>
        SentToA3,
    }

    /// <summary>
    /// Enum representing the various statuses a quote detail can have.
    /// </summary>
    public enum QuoteDetailStatus
    {
        /// <summary>
        /// Quote detail has been initiated.
        /// </summary>
        Initiated = 9,

        /// <summary>
        /// Address standardization is pending.
        /// </summary>
        AddressStdPending,

        /// <summary>
        /// Address standardization was successful.
        /// </summary>
        AddressStdSuccess,

        /// <summary>
        /// Address is invalid.
        /// </summary>
        InvalidAddress,

        /// <summary>
        /// An error occurred during address standardization.
        /// </summary>
        AddressStdError,

        /// <summary>
        /// Request for quote (RFQ) is pending.
        /// </summary>
        PendingRFQ,

        /// <summary>
        /// Getting quote details is pending.
        /// </summary>
        PendingGetQuoteDetails,

        /// <summary>
        /// RFQ failed.
        /// </summary>
        RFQFail,

        /// <summary>
        /// RFQ timed out.
        /// </summary>
        RFQTimeout,

        /// <summary>
        /// Getting quote details failed.
        /// </summary>
        GetQuoteDetailsFail,

        /// <summary>
        /// Getting quote details timed out.
        /// </summary>
        GetQuoteDetailsTimeout,

        /// <summary>
        /// Product and pricing information is pending.
        /// </summary>
        ProductandPricingPending,

        /// <summary>
        /// PIM (Product Information Management) has been completed.
        /// </summary>
        CompletedPIM,

        /// <summary>
        /// CMS (Content Management System) has been completed.
        /// </summary>
        CompletedCMS,

        /// <summary>
        /// No carrier was found.
        /// </summary>
        NoCarrierFound,

        /// <summary>
        /// No PIM product was found.
        /// </summary>
        NoPIMProductFound,

        /// <summary>
        /// No CMS cost was found.
        /// </summary>
        NoCMSCostFound,

        /// <summary>
        /// An error occurred in PIM.
        /// </summary>
        ErrorPIM,

        /// <summary>
        /// An error occurred in CMS.
        /// </summary>
        ErrorCMS,

        /// <summary>
        /// Network intelligence is pending.
        /// </summary>
        PendingNetworkIntelligence,

        /// <summary>
        /// Building silver is pending.
        /// </summary>
        PendingBuildingSilver,

        /// <summary>
        /// Network intelligence timed out.
        /// </summary>
        NetworkIntelligenceTimeOut,

        /// <summary>
        /// Building silver timed out.
        /// </summary>
        BuildingSilverTimeOut,

        /// <summary>
        /// No provider mapping was found.
        /// </summary>
        NoProviderMappingFound,

        /// <summary>
        /// Footprint failed.
        /// </summary>
        FootprintFailed,

        /// <summary>
        /// Direct carrier is pending.
        /// </summary>
        PendingDirectCarrier,

        /// <summary>
        /// No quote was found.
        /// </summary>
        NoQuoteFound,

        /// <summary>
        /// Network intelligence failed.
        /// </summary>
        FailedNetworkIntelligence,

        /// <summary>
        /// Building silver failed.
        /// </summary>
        FailedBuildingSilver,

        /// <summary>
        /// No address network intelligence failed.
        /// </summary>
        FailedNoAddressNetworkIntelligence,

        /// <summary>
        /// No record was found.
        /// </summary>
        NoRecordFound,

        /// <summary>
        /// No ebonded carrier was found.
        /// </summary>
        NoEbondedCarrierFound,

        /// <summary>
        /// NPANXX is pending.
        /// </summary>
        PendingNPANXX,

        /// <summary>
        /// Internal POTS response has been saved.
        /// </summary>
        SaveInternalPOTSResponse,

        /// <summary>
        /// POTS validation error.
        /// </summary>
        PotsValidationError,

        /// <summary>
        /// Footprint failed for POTS.
        /// </summary>
        FootprintFailedPots,

        /// <summary>
        /// Ebonded carrier failed.
        /// </summary>
        EbondedCarrierFailed,

        /// <summary>
        /// RFQ is unavailable.
        /// </summary>
        RFQUnavailable,

        /// <summary>
        /// Location is outside USA.
        /// </summary>
        LocationOutsideUSA,

        /// <summary>
        /// Location is not grid eligible.
        /// </summary>
        NotGridEligibleLocation,

        /// <summary>
        /// Invalid input for MasterStream.
        /// </summary>
        MasterStreamInvalidInput,

        /// <summary>
        /// MasterStream API calls have been exhausted.
        /// </summary>
        MasterStreamAPICallsExhausted,

        /// <summary>
        /// An unhandled exception occurred.
        /// </summary>
        UnhandledException,

        /// <summary>
        /// Location is not VOC eligible.
        /// </summary>
        NotVOCEligibleLocation,

        /// <summary>
        /// No Business Unit Found.
        /// </summary>
        NoBusinessUnitFound,
    }

    /// <summary>
    /// Enum representing the various statuses a process can have.
    /// </summary>
    public enum ProcessStatus
    {
        /// <summary>
        /// Process has been initiated.
        /// </summary>
        Initiated = 1,

        /// <summary>
        /// Process has been submitted.
        /// </summary>
        Submitted,

        /// <summary>
        /// Process has been completed.
        /// </summary>
        Completed,

        /// <summary>
        /// An error occurred in the process.
        /// </summary>
        Error,
    }

    public enum SpecialPriceStatus
    {
        SpecialPriceApplied,
        ManualSpecialPricingReviewRequired
    }
}
