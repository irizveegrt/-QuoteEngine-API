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
                
               
              
                // TODO: update status
                // TODO: check if batch is complete
                // TODO: prepare package to publish to A3
                //if (IsQuoteCompleted)
                {
                    var quoteDbContext = _repository.GetQuoteService(context.Message.QuoteRequesttId).Result.ToList();
                    bool IsAllPimCallDone = quoteDbContext.All(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.CompletedPIM.ToString());

                    bool IsAnyPending =
                        quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.Initiated.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdPending.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdSuccess.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingRFQ.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingGetQuoteDetails.ToString())
                        || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus ==QuoteDetailStatus.ProductandPricingPending.ToString());


                    if (IsAllPimCallDone || IsAnyPending == false)
                    {
                        bool isAdded = QuoteEngineAPI.Service.tempQuote.AddQuote(context.Message.QuoteRequesttId);
                        if (isAdded) //Queue Replicate Issue: If newlyAdded then only send to A3: This is to send Only one time
                        {
                            if (IsAllPimCallDone)
                                await _repository.UpdateQuoteStatus(context.Message.QuoteRequesttId, QuoteLevelStatus.CompletedPricing.ToString());
                            else
                                await _repository.UpdateQuoteStatus(context.Message.QuoteRequesttId, QuoteLevelStatus.ManualReviewNeeded.ToString());

                            #region Auto Push to A3
                            var result = await _quoteAutoResponseService.QuoteFinalResponse(context.Message.QuoteRequesttId);
                            #endregion
                        }

                    }
                }
                if (context.Message != null && context.Message._msResponse != null)
                {
                    _logger.LogInformation("Service Availability Response Event consumed successfully. ms response:{0}", context.Message._msResponse);

                    if (context.Message != null && context.Message._msResponse != null && context.Message._msResponse.rfqNotes != null && context.Message._msResponse.rfqStatus != null)
                    {
                        _logger.LogInformation("Service Availability Response Event consumed successfully. notes:{0}, status:{1}", context.Message._msResponse.rfqNotes, context.Message._msResponse.rfqStatus);
                    }
                }
                else
                {
                    _logger.LogInformation("Service Availability Response Event consumed successfully. MS response is null ");
                }

            });
        }


    }
}
