using AutoMapper;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using QE.Business.Entities;
using System;
using System.Threading.Tasks;
using System.Linq;
using QuoteEngineAPI.Service;

namespace QuoteEngineAPI.EventBusConsumer
{
    public class ServiceAvailabilityResponseEventConsumer : IConsumer<ServiceAvailabilityDIAResponseEvent>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<ServiceAvailabilityResponseEventConsumer> _logger;

        private readonly QuoteRepository _repository;
        private readonly QuoteAutoResponseService _quoteAutoResponseService;
        // private readonly ServerConfiguration _config;

        public ServiceAvailabilityResponseEventConsumer(IMapper mapper, ILogger<ServiceAvailabilityResponseEventConsumer> logger,
            QuoteRepository repository, QuoteAutoResponseService quoteAutoResponseService
            // IOptionsMonitor<ServerConfiguration> config
            )
        {
            // _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _repository = repository;
            _quoteAutoResponseService = quoteAutoResponseService;
            // _config = config.CurrentValue;

        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIAResponseEvent> context)
        {
            
            await Task.Run(async ( ) =>
            {
                if(context == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context null" );
                    return;
                }

                _logger.LogInformation("Service Availability Event RESPONSE consume started. {0}", context.Message);
                
                // TODO: implement batching to update QuoteStatus only once all products are done - for now we assume only 1 product/1 location.
                if(context.Message == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context message empty");
                    return;
                }
                
                bool IsQuoteCompleted = false;

                if (context.Message != null && context.Message._msResponse == null )
                {
                    _logger.LogInformation("Service Availability Event RESPONSE: No Quotes for the adfress provided.");


                    await _repository.UpdateQuoteDetailStatus(Convert.ToInt32(context.Message.QuoteRequestLocationProductID),
                        (
                            context.Message.comment.Contains("MS RFQ") ? (int)QuoteDetailStatus.RFQFail 
                            : (int)QuoteDetailStatus.GetQuoteDetailsFail
                        ));
                    //await _repository.UpdateQuoteStatus(context.Message.QuoteRequesttId, (int)QuoteLevelStatus.PendingPrequalification);
                    
                    return;
                }
                else if (context.Message != null && context.Message._msResponse != null && context.Message._pimResponse == null)
                {
                    await _repository.UpdateQuoteDetailStatus(context.Message.QuoteRequestLocationProductID, (int)QuoteDetailStatus.ErrorPIM);
                    //await _repository.UpdateQuoteStatus(context.Message.QuoteRequesttId, (int)QuoteLevelStatus.ProductAndPricingPending);
                }
                else if (context.Message != null && context.Message._msResponse != null && context.Message._pimResponse!=null )
                {
                    await _repository.UpdateQuoteDetailStatus(context.Message.QuoteRequestLocationProductID, (int)QuoteDetailStatus.CompletedPIM);
                    IsQuoteCompleted = true;
                }
              
                // TODO: update status
                // TODO: check if batch is complete
                // TODO: prepare package to publish to A3
                //if (IsQuoteCompleted)
                {
                    var quoteDbContext = _repository.GetQuoteService(context.Message.QuoteRequesttId).Result.ToList();
                    bool IsAllPimCallDone = quoteDbContext.All(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.CompletedPIM.ToString());

                    bool IsAllPending =
                        quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdPending.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdSuccess.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingGetQuoteDetails.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus ==QuoteDetailStatus.PendingRFQ.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus ==QuoteDetailStatus.ProductandPricingPending.ToString());

                    //|| quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.RFQFail.ToString())
                    //|| quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.GetQuoteDetailsFail.ToString())
                    //|| quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.ErrorPIM.ToString())

                    //|| quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdPending.ToString())

                    if (IsAllPimCallDone || IsAllPending == false)
                    {
                        bool isAdded = QuoteEngineAPI.Service.tempQuote.AddQuote(context.Message.QuoteRequesttId);
                        if (isAdded) //Queue Replicate Issue: If newlyAdded then only send to A3: This is to send Only one time
                        {
                            if (IsAllPimCallDone)
                                await _repository.UpdateQuoteStatus(context.Message.QuoteRequesttId, (int)QuoteLevelStatus.CompletedPricing);
                            else
                                await _repository.UpdateQuoteStatus(context.Message.QuoteRequesttId, (int)QuoteLevelStatus.ManualReviewNeeded);

                            #region Auto Push to A3
                            var result = await _quoteAutoResponseService.QuoteFinalResponse(context.Message.QuoteRequesttId);
                            #endregion
                        }

                    }
                }

                
                _logger.LogInformation("Service Availability Response Event consumed successfully. notes:{0}, status:{1}", context.Message._msResponse.rfqNotes, context.Message._msResponse.rfqStatus);
            });
        }


    }
}
