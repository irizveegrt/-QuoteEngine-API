using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Domain.Model;
using DomainQE.Configuration;
using DomainQE.Models;
using DomainQE.Repositories;
using Elastic.Apm.Api;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QE.Business.Entities;
using RestSharp;

namespace QuoteEngineAPI.EventBusConsumer
{
    /// <summary>
    /// The AddressResponseEventConsumer class is responsible for consuming the AddressStandardizeResponseEventList from the context. It processes the list of events, updates the status of quotes and products, and sends appropriate messages to various queues for further processing.
    /// </summary>
    public class AddressResponseEventConsumer : IConsumer<AddressStandardizeResponseEventList>
    {
        /// <summary>
        /// The IMapper interface is used to map one object to another. In this case, it is used to map the AddressStandardizeResponseEventList to the Quote object.
        /// </summary>
        private readonly IMapper _mapper;

        /// <summary>
        /// The ILogger interface is used to log information about the application's runtime behavior.
        /// </summary>
        private readonly ILogger<AddressResponseEventConsumer> _logger;

        /// <summary>
        /// The QuoteRepository is used to interact with the database and perform CRUD operations on the Quote object.
        /// </summary>
        private readonly QuoteRepository _repository;

        /// <summary>
        /// The ISendEndpointProvider interface is used to send messages to the message bus.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// The ServerConfiguration object is used to get the configuration settings from the appsettings.json file.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// A boolean value to determine if the process is of high priority.
        /// </summary>
        private static bool highPriority = false;

        /// <summary>
        /// A Stopwatch object to measure the time taken by the process.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The last time the process was called.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// A dictionary to hold the dependencies of the process.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// Represents the current web hosting environment.
        /// </summary>
        /// <remarks>
        /// This property is used to get information about the web hosting environment an application is running in.
        /// </remarks>
        private readonly IWebHostEnvironment _env;

        /// <summary>
        /// Represents a list of Canadian states.
        /// </summary>
        /// <remarks>
        /// This list is used to validate and standardize addresses in Canada. The list includes the abbreviations of all Canadian provinces and territories.
        /// </remarks>
        private List<string> canadaStates = new List<string>(
            new string[]
            {
                "BC",
                "ON",
                "QC",
                "SK",
                "NL",
                "PE",
                "NS",
                "NB",
                "MB",
                "AB",
                "YT",
                "NT",
                "NU",
            }
        );

        /// <summary>
        /// The AddressResponseEventConsumer constructor is used to initialize the IMapper, ILogger, QuoteRepository, ISendEndpointProvider, and ServerConfiguration objects.
        /// </summary>
        /// <param name="mapper">The IMapper object used to map one object to another.</param>
        /// <param name="config">The IOptionsMonitor object used to get the configuration settings from the appsettings.json file.</param>
        /// <param name="logger">The ILogger object used to log information about the application's runtime behavior.</param>
        /// <param name="repository">The QuoteRepository object used to interact with the database and perform CRUD operations on the Quote object.</param>
        /// <param name="sendEndpointProvider">The ISendEndpointProvider object used to send messages to the message bus.</param>
        /// <param name="env">The current web hosting environment</param>
        public AddressResponseEventConsumer(
            IMapper mapper,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<AddressResponseEventConsumer> logger,
            QuoteRepository repository,
            ISendEndpointProvider sendEndpointProvider,
            IWebHostEnvironment env
        )
        {
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _repository = repository;
            _sendEndpointProvider = sendEndpointProvider;
            _config = config.CurrentValue;
            _env = env;
            Dependencies = new Dictionary<string, string>()
            {
                { "Address_Service", _config.AddressUrl },
                { "Service_Availability_Service", _config.ServiceAvailabilityUrl },
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// Checks if the provided address is Canadian.
        /// </summary>
        /// <param name="address">The address to be checked. This is an instance of the AddressStandardizeResponseEvent class.</param>
        /// <param name="isExternalPartner">A boolean value indicating whether the address is associated with an external partner.</param>
        /// <returns>
        /// Returns a boolean value. If the address is Canadian, it returns true. Otherwise, it returns false.
        /// </returns>
        /// <remarks>
        /// The function behaves based on the EnvironmentName, in Development, the code uses the external partner bool, otherwise it does not.
        /// In Dev, even if the Address is Canadian, this returns false, so as to allow the address to be quoted for the product requested.
        /// When NOT in Dev, if the address is Canadian, it returns true, which will not allow the address to be quoted for the requested products
        /// </remarks>
        private bool IsAddressCanadian(
            AddressStandardizeResponseEvent address,
            bool isExternalPartner
        )
        {
            if (_env.EnvironmentName.Equals("SIT", StringComparison.InvariantCultureIgnoreCase))
            {
                if (address?.CountryCode != null && !string.IsNullOrEmpty(address.CountryCode))
                {
                    return address.CountryCode.Equals(
                            "CA",
                            StringComparison.InvariantCultureIgnoreCase
                        ) && !isExternalPartner;
                }
                else
                {
                    return address.PostalCode.Any(x => char.IsLetter(x))
                        && canadaStates.Where(x => x.Contains(address.State)).Any()
                        && !isExternalPartner;
                }
            }
            else
            {
                if (address?.CountryCode != null && !string.IsNullOrEmpty(address.CountryCode))
                {
                    return address.CountryCode.Equals(
                        "CA",
                        StringComparison.InvariantCultureIgnoreCase
                    );
                }
                else
                {
                    return address.PostalCode.Any(x => char.IsLetter(x))
                        && canadaStates.Where(x => x.Contains(address.State)).Any();
                }
            }
        }

        protected async Task<bool> GetChildMacnumsForLocation(List<AddressStandardizeResponseEvent> addresses)
        {
            bool result = false;

            //if (addresses.All(x => Shared.IsA3OrDev(x.CompanyID)))
            if (addresses.All(x => Shared.IsA3OrDev(x.CompanyID) && x?.SalesforceCompanyID != null && !string.IsNullOrEmpty(x.SalesforceCompanyID)))
            {
                List<(string salesforceCompanyId, string melissaDataKey)> uniqueIds = new List<(string salesforceCompanyId, string melissaDataKey)>();

                foreach (var address in addresses) 
                {
                    if (
                        !string.IsNullOrEmpty(address?.SalesforceCompanyID)
                        && !string.IsNullOrEmpty(address?.MelissaDataKey)
                        && !uniqueIds.Contains((address.SalesforceCompanyID, address.MelissaDataKey))
                    )
                    {
                        uniqueIds.Add((salesforceCompanyId: address.SalesforceCompanyID, melissaDataKey: address.MelissaDataKey));
                    }
                }

                if (uniqueIds.Count > 0) 
                {
                    //todo
                    _logger.LogInformation($"Comp: {uniqueIds[0].salesforceCompanyId} | MD Key: {uniqueIds[0].melissaDataKey}");
                }
            }

            return result;
        }

        /// <summary>
        /// This asynchronous method is used to consume the AddressStandardizeResponseEventList from the context. It processes the list of events, updates the status of quotes and products, and sends appropriate messages to various queues for further processing.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the AddressStandardizeResponseEventList to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This method performs several operations including:
        /// - Waking up downstream APIs if they are not already awake.
        /// - Checking the results of each event in the list and updating the status of the corresponding quote and product.
        /// - Sending messages to various queues for further processing based on the product type and other conditions.
        /// - Logging information and critical errors.
        /// </remarks>
        /// <exception cref="Exception">Thrown when an unhandled exception occurs during the processing of the events.</exception>
        public async Task Consume(ConsumeContext<AddressStandardizeResponseEventList> context)
        {
            ITransaction transaction = APM.getTransaction("AddressResponseConsumer", ApiConstants.TypeRequest);

            try
            {
                _logger.LogInformation(
                    "Address Standardize Event RESPONSE consume started. {0}",
                    context.Message
                );
                _logger.LogInformation(
                    $"Source: {context.SourceAddress.AbsoluteUri} | Host: {context.SourceAddress.Host}"
                );

                if (
                    context.SourceAddress.AbsoluteUri.Contains(
                        "SIT",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                    || context.SourceAddress.Host.Contains(
                        "SIT",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                    || context.SourceAddress.AbsoluteUri.Contains(
                        "localhost",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                    || context.SourceAddress.Host.Contains(
                        "localhost",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    _env.EnvironmentName = "SIT";
                }

                //check and wake up downstream APIs if not already awake. - this is case where Queue for addresses is backlogged for 20+ min address API will fall asleep.
                AwakeDownstreamAPIs(_logger);

                int quoteRequestID;
                bool isCanada = false;

                var _list = context.Message.eventlist;

                await GetChildMacnumsForLocation(_list);

                foreach (var e in _list)
                {
                    _logger.LogInformation(
                        $"Address Event Data: {e.AddressLine1}, {e.QuoteRequestLocationID}, {e.Results}"
                    );

                    //1. Get LocationQuotes
                    var quoteServicableDbContext = _repository
                        .GetQuoteServiceByLocation(Convert.ToInt32(e.QuoteRequestLocationID))
                        .Result.ToList();
                    quoteRequestID = quoteServicableDbContext[0].QuoteRequestID;

                    //await GetChildMacnumsForLocation(quoteServicableDbContext);

                    // get products for quote -
                    // SKIP ae09 ERROR OTHERWISE IT IS AN ERROR.
                    var isSuccess =
                        e.Results.Contains("AS")
                        || e.Results.Contains("AE02")
                        || e.Results.Contains("AE10")
                            ? true
                            : false;
                    bool isExternalPartner = quoteServicableDbContext.All(x =>
                        !string.IsNullOrEmpty(x.CompanyID)
                    ); // True = External Partner | False = A3
                    isCanada = IsAddressCanadian(e, isExternalPartner);

                    if (isExternalPartner)
                    {
                        var firstLocation = quoteServicableDbContext.FirstOrDefault();

                        if (firstLocation != null && !string.IsNullOrEmpty(firstLocation.CompanyID))
                        {
                            transaction.SetLabel(
                                "Company",
                                $"{(Shared.StringHelper.CompareString(firstLocation.CompanyID, "g360", Shared.StringHelper.ComparisonType.Contains) ? "G360" : firstLocation.CompanyID)}"
                            );
                        }
                    }
                    else
                    {
                        transaction.SetLabel(
                            "Company",
                            "A3"
                        );
                    }

                    // TODO: refactor so that it works with groups of products/quotes batching for status updates. assumes just 1 quote/product/location.
                    await _repository.UpdateQuoteStatus(
                        quoteRequestID,
                        QuoteLevelStatus.AddressStdComplete.ToString()
                    );

                    bool hasAddressSkipProduct = false; //Check Product that does not need Address Std
                    bool hasAddressReqProduct = false; //Check Product that need Address Std

                    //Update all product status with same location
                    foreach (var item in quoteServicableDbContext)
                    {
                        if (isCanada)
                        {
                            await _repository.UpdateQuoteDetailStatus(
                                item.product.QuoteRequestLocationProductId,
                                QuoteDetailStatus.LocationOutsideUSA.ToString()
                            );
                            //Quote: manualreview
                        }
                        else
                        {
                            if (
                                item.product.ProductType.ToUpper() == "EQUIPMENT"
                                || item.product.ProductType.ToUpper() == "GUARDIAN"
                                || item.product.ProductType.ToUpper() == "EPIK"
                                || item.product.ProductType.ToUpper() == "POTS"
                                || (
                                    !string.IsNullOrEmpty(item.product.ProductFamily)
                                    && item.product.ProductFamily.ToUpper() == "VOIP"
                                )
                                || item.product.ProductType.ToUpper() == "MOBILITY"
                                || item.product.ProductType.ToUpper() == "EDGEBOOT"
                                || item.product.ProductType.ToUpper().Replace(" ","") == "MANAGEDSTARLINK"
                            )
                            {
                                hasAddressSkipProduct = true;
                                //Product Status: Force AddressStdSuccess
                                await _repository.UpdateQuoteDetailStatus(
                                    item.product.QuoteRequestLocationProductId,
                                    QuoteDetailStatus.AddressStdSuccess.ToString()
                                );
                            }
                            else
                            {
                                hasAddressReqProduct = true;
                                await _repository.UpdateQuoteDetailStatus(
                                    item.product.QuoteRequestLocationProductId,
                                    isSuccess
                                        ? QuoteDetailStatus.AddressStdSuccess.ToString()
                                        : QuoteDetailStatus.AddressStdError.ToString()
                                );
                            }
                        }
                    }

                    //Allow to Not Process due to Std Address Failed or Error
                    bool AllowProcessProduct = hasAddressReqProduct && isSuccess;

                    //Set Quote Status : Manual Review: If is Cananda address , or for all that need address Std but failed
                    if (isCanada || (hasAddressReqProduct && !hasAddressSkipProduct && !isSuccess))
                    {
                        var returnResponseEventData = new ServiceAvailabilityDIAResponseEvent()
                        {
                            QuoteRequestId = quoteRequestID,
                        };
                        await _repository.UpdateQuoteStatus(
                            quoteRequestID,
                            QuoteLevelStatus.ManualReviewNeeded.ToString()
                        );
                        var provider = await _sendEndpointProvider.GetSendEndpoint(
                            new Uri("queue:" + EventBusConstants.ServiceResponseDIAQueue)
                        );
                        await provider.Send<ServiceAvailabilityDIAResponseEvent>(
                            returnResponseEventData
                        );

                        continue; // Move to next Location i.e e.RecordID
                    }
                    else //if (isSuccess)
                    {
                        //2.1 Add Filter to get DIA
                        if (AllowProcessProduct)
                        {
                            #region DIA Process
                            var quoteServicableDbContext_DIA = quoteServicableDbContext
                                .Where(p =>
                                    p.product.ProductType.ToUpper() == "DIA"
                                    || p.product.ProductType.ToUpper() == "GSE"
                                    || p.product.ProductType.ToUpper() == "PIP"
                                )
                                .ToList<QuoteServicableDB>();

                            foreach (var item_DIA in quoteServicableDbContext_DIA)
                            {
                                if (!item_DIA.OneIntake && item_DIA.product.AccessType.ToUpper() == "GE")
                                {
                                    double currentSpeed;
                                    double limitSpeed = 100;
                                    var invalid_speed = false;
                                    if (
                                        double.TryParse(
                                            item_DIA.product.DownloadCircuitSpeedinMbps,
                                            out currentSpeed
                                        )
                                    )
                                    {
                                        invalid_speed = currentSpeed < limitSpeed;
                                    }
                                    if (invalid_speed)
                                    {
                                        // set status to invalid input and SKIP this item
                                        await _repository.UpdateQuoteDetailStatus(
                                            item_DIA.product.QuoteRequestLocationProductId,
                                            QuoteDetailStatus.MasterStreamInvalidInput.ToString()
                                        );

                                        // update quote Status - and send through to Queue.
                                        var returnResponseEventData =
                                            new ServiceAvailabilityDIAResponseEvent()
                                            {
                                                QuoteRequestId = quoteRequestID,
                                            };
                                        var providerGeneric =
                                            await _sendEndpointProvider.GetSendEndpoint(
                                                new Uri(
                                                    "queue:"
                                                        + EventBusConstants.ServiceResponseDIAQueue
                                                )
                                            );
                                        await providerGeneric.Send<ServiceAvailabilityDIAResponseEvent>(
                                            returnResponseEventData
                                        );

                                        continue;
                                    }
                                }

                                //3. Publish
                                if (
                                        item_DIA != null
                                        && item_DIA.OneIntake == true
                                        && Shared.IsA3OrDev(item_DIA.CompanyID)
                                    )
                                {
                                    var _oneIntakeDIA = new OneIntakeDIAEvent()
                                    {
                                        QuoteRequestId = item_DIA.QuoteRequestID,
                                        CompanyID = item_DIA.CompanyID,
                                        QuoteBusinessUnit = item_DIA.QuoteBusinessUnit,
                                        QuoteCurrencyType = item_DIA.QuoteCurrencyType,
                                        QuoteRequestLocationId = item_DIA.location.QuoteRequestLocationID,
                                        QuoteRequestLocationProductIds = new List<int>(),
                                        Locations = new List<OneIntakeNetworkIntelligenceApiV6Location>()
                                    };

                                    foreach (var item in quoteServicableDbContext_DIA)
                                    {
                                        _oneIntakeDIA.QuoteRequestLocationProductIds.Add(
                                            item.product.QuoteRequestLocationProductId    
                                        );

                                        _oneIntakeDIA.Locations.Add(
                                            new OneIntakeNetworkIntelligenceApiV6Location()
                                            {
                                                Street = item.location.street,
                                                Street2 = item.location.street2,
                                                City = item.location.city,
                                                State = item.location.state,
                                                Zip = item.location.zip,
                                                Country = item.location.country,
                                                CountryName = item.location.countryName,
                                                QuoteRequestLocationProductId = item.product.QuoteRequestLocationProductId,
                                                ProductType = item.product.ProductType,
                                                ProductDesc = item.product.ProductDesc,
                                                vendor = item.product.ProductVendor,
                                                IPQty = item.product.IpQuantity ?? "",
                                                DownloadCircuitSpeedinMbps = item.product.DownloadCircuitSpeedinMbps ?? "",
                                                UploadCircuitSpeedinMbps = item.product.UploadCircuitSpeedinMbps ?? "",
                                            }
                                        );
                                    }

                                    var provider = await _sendEndpointProvider.GetSendEndpoint(
                                        new Uri("queue:" + EventBusConstants.OneIntakeDIAQueue)
                                    );
                                    await provider.Send<OneIntakeDIAEvent>(_oneIntakeDIA);
                                }
                                else if (
                                    item_DIA != null
                                    && !string.IsNullOrEmpty(item_DIA.CompanyID)                                     
                                    && item_DIA.CompanyID.Contains(
                                        "grt",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    && item_DIA.CompanyID.Contains(
                                        "g360",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )                                    
                                )
                                {
                                    ServiceAvailabilityDIARequestG360Event _objPublishDIAG360 =
                                        new ServiceAvailabilityDIARequestG360Event()
                                        {
                                            QuoteRequesttId = item_DIA.QuoteRequestID,
                                            CompanyID = item_DIA.CompanyID,
                                            QuoteRequestLocationId = item_DIA
                                                .location
                                                .QuoteRequestLocationID,
                                            QuoteRequestLocationProductId = item_DIA
                                                .product
                                                .QuoteRequestLocationProductId,
                                            QuoteBusinessUnit = item_DIA.QuoteBusinessUnit,
                                            QuoteCurrencyType = item_DIA.QuoteCurrencyType,
                                            productFamily = item_DIA.product.ProductFamily,
                                            ProductType = item_DIA.product.ProductType,
                                            ProductDesc = item_DIA.product.ProductDesc,
                                            AccessType = item_DIA.product.AccessType,
                                            SpeedInMbps = item_DIA.product.DisplaySpeed,

                                            _msDiaRquest = new MSRequest()
                                            {
                                                customerInfo = new customerInfo()
                                                {
                                                    company = item_DIA.customerInfo.company,
                                                    contact = item_DIA.customerInfo.contact,
                                                    email = item_DIA.customerInfo.email,
                                                    phone = item_DIA.customerInfo.phone,
                                                },
                                                locations = new List<LocationService>
                                                {
                                                    new LocationService()
                                                    {
                                                        location_name = item_DIA
                                                            .location
                                                            .location_name,
                                                        npanxx =
                                                            item_DIA.location.npanxx == null
                                                                ? ""
                                                                : item_DIA.location.npanxx.Substring(
                                                                    0,
                                                                    6
                                                                ),
                                                        street = item_DIA.location.street,
                                                        city = item_DIA.location.city,
                                                        state = item_DIA.location.state,
                                                        zip = item_DIA.location.zip,
                                                        country = item_DIA.location.countryName,
                                                    },
                                                },

                                                terms = item_DIA.product.Term,
                                            },
                                        };
                                    var provider = await _sendEndpointProvider.GetSendEndpoint(
                                        new Uri("queue:" + EventBusConstants.ServiceDIAG360Queue)
                                    );
                                    await provider.Send<ServiceAvailabilityDIARequestG360Event>(
                                        _objPublishDIAG360
                                    );
                                }
                                else if (item_DIA != null)
                                {
                                    highPriority = !highPriority;
                                    if (highPriority)
                                    {
                                        ServiceAvailabilityDIARequestHPEvent _objPublishDIA =
                                            new ServiceAvailabilityDIARequestHPEvent()
                                            {
                                                QuoteRequesttId = item_DIA.QuoteRequestID,
                                                CompanyID = item_DIA.CompanyID,
                                                QuoteRequestLocationId = item_DIA
                                                    .location
                                                    .QuoteRequestLocationID,
                                                QuoteRequestLocationProductId = item_DIA
                                                    .product
                                                    .QuoteRequestLocationProductId,
                                                QuoteBusinessUnit = item_DIA.QuoteBusinessUnit,
                                                QuoteCurrencyType = item_DIA.QuoteCurrencyType,
                                                productFamily = item_DIA.product.ProductFamily,
                                                ProductType = item_DIA.product.ProductType,
                                                ProductDesc = item_DIA.product.ProductDesc,
                                                AccessType = item_DIA.product.AccessType,
                                                SpeedInMbps = item_DIA.product.DisplaySpeed,

                                                _msDiaRquest = new MSRequest()
                                                {
                                                    customerInfo = new customerInfo()
                                                    {
                                                        company = item_DIA.customerInfo.company,
                                                        contact = item_DIA.customerInfo.contact,
                                                        email = item_DIA.customerInfo.email,
                                                        phone = item_DIA.customerInfo.phone,
                                                    },
                                                    locations = new List<LocationService>
                                                    {
                                                        new LocationService()
                                                        {
                                                            location_name = item_DIA
                                                                .location
                                                                .location_name,
                                                            npanxx =
                                                                item_DIA.location.npanxx == null
                                                                    ? ""
                                                                    : item_DIA.location.npanxx.Substring(
                                                                        0,
                                                                        6
                                                                    ),
                                                            street = item_DIA.location.street,
                                                            city = item_DIA.location.city,
                                                            state = item_DIA.location.state,
                                                            zip = item_DIA.location.zip,
                                                            country = item_DIA.location.countryName,
                                                        },
                                                    },

                                                    terms = item_DIA.product.Term,
                                                },
                                            };
                                        var provider = await _sendEndpointProvider.GetSendEndpoint(
                                            new Uri("queue:" + EventBusConstants.ServiceDIAHPQueue)
                                        );
                                        await provider.Send<ServiceAvailabilityDIARequestHPEvent>(
                                            _objPublishDIA
                                        );
                                    }
                                    else
                                    {
                                        ServiceAvailabilityDIARequestEvent _objPublishDIA =
                                            new ServiceAvailabilityDIARequestEvent()
                                            {
                                                QuoteRequesttId = item_DIA.QuoteRequestID,
                                                CompanyID = item_DIA.CompanyID,
                                                QuoteRequestLocationId = item_DIA
                                                    .location
                                                    .QuoteRequestLocationID,
                                                QuoteRequestLocationProductId = item_DIA
                                                    .product
                                                    .QuoteRequestLocationProductId,
                                                QuoteBusinessUnit = item_DIA.QuoteBusinessUnit,
                                                QuoteCurrencyType = item_DIA.QuoteCurrencyType,
                                                productFamily = item_DIA.product.ProductFamily,
                                                ProductType = item_DIA.product.ProductType,
                                                ProductDesc = item_DIA.product.ProductDesc,
                                                AccessType = item_DIA.product.AccessType,
                                                SpeedInMbps = item_DIA.product.DisplaySpeed,

                                                _msDiaRquest = new MSRequest()
                                                {
                                                    customerInfo = new customerInfo()
                                                    {
                                                        company = item_DIA.customerInfo.company,
                                                        contact = item_DIA.customerInfo.contact,
                                                        email = item_DIA.customerInfo.email,
                                                        phone = item_DIA.customerInfo.phone,
                                                    },
                                                    locations = new List<LocationService>
                                                    {
                                                        new LocationService()
                                                        {
                                                            location_name = item_DIA
                                                                .location
                                                                .location_name,
                                                            npanxx =
                                                                item_DIA.location.npanxx == null
                                                                    ? ""
                                                                    : item_DIA.location.npanxx.Substring(
                                                                        0,
                                                                        6
                                                                    ),
                                                            street = item_DIA.location.street,
                                                            city = item_DIA.location.city,
                                                            state = item_DIA.location.state,
                                                            zip = item_DIA.location.zip,
                                                            country = item_DIA.location.countryName,
                                                        },
                                                    },

                                                    terms = item_DIA.product.Term,
                                                },
                                            };
                                        var provider = await _sendEndpointProvider.GetSendEndpoint(
                                            new Uri("queue:" + EventBusConstants.ServiceDIAQueue)
                                        );
                                        await provider.Send<ServiceAvailabilityDIARequestEvent>(
                                            _objPublishDIA
                                        );
                                    }
                                }

                                await _repository.UpdateQuoteStatus(
                                    item_DIA.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }

                            #endregion
                        }

                        //2.2 Add Filter to get Broadband
                        if (AllowProcessProduct)
                        {
                            #region Broadband Process
                            var quoteServicableDbContext_BB = quoteServicableDbContext
                                .Where(p => p.product.ProductType.ToUpper() == "BROADBAND")
                                .ToList<QuoteServicableDB>();

                            if (
                                quoteServicableDbContext_BB != null
                                && quoteServicableDbContext_BB.Count >= 1
                            )
                            {
                                var item_BB = quoteServicableDbContext_BB.FirstOrDefault();

                                if (
                                    item_BB != null
                                    && item_BB.OneIntake == true
                                    && Shared.IsA3OrDev(item_BB.CompanyID)
                                )
                                {
                                    var _oneIntakeBB = new OneIntakeBroadbandEvent()
                                    {
                                        QuoteRequestLocationId = item_BB
                                            .location
                                            .QuoteRequestLocationID,
                                        QuoteRequestId = item_BB.QuoteRequestID,
                                        CompanyID = item_BB.CompanyID,
                                        QuoteBusinessUnit = item_BB.QuoteBusinessUnit,
                                        QuoteCurrencyType = item_BB.QuoteCurrencyType,
                                        QuoteRequestLocationProductIds = new List<int>(),
                                        Locations =
                                            new List<OneIntakeNetworkIntelligenceApiV6Location>(),
                                    };

                                    foreach (var item in quoteServicableDbContext_BB)
                                    {
                                        _oneIntakeBB.QuoteRequestLocationProductIds.Add(
                                            item.product.QuoteRequestLocationProductId
                                        );

                                        _oneIntakeBB.Locations.Add(
                                            new OneIntakeNetworkIntelligenceApiV6Location()
                                            {
                                                City = item.location.city,
                                                State = item.location.state,
                                                Street = item.location.street,
                                                Street2 = item.location.street2,
                                                Zip = item.location.zip,
                                                Country = item.location.country,
                                                CountryName = item.location.countryName,
                                                DownloadCircuitSpeedinMbps =
                                                    item.product.DownloadCircuitSpeedinMbps ?? "",
                                                UploadCircuitSpeedinMbps =
                                                    item.product.UploadCircuitSpeedinMbps ?? "",
                                                IPQty = item.product.IpQuantity ?? "",
                                                vendor = item.product.ProductVendor,
                                                QuoteRequestLocationProductId =
                                                    item.product.QuoteRequestLocationProductId,
                                                AccessType = item.product.AccessType,
                                                AccessType2 = item.product.AccessType2
                                            }
                                        );
                                    }

                                    var provider = await _sendEndpointProvider.GetSendEndpoint(
                                        new Uri("queue:" + EventBusConstants.OneIntakeBBQueue)
                                    );
                                    await provider.Send<OneIntakeBroadbandEvent>(_oneIntakeBB);
                                }
                                else
                                {
                                    //Now Publish to bb-Queue  : Single Location but contains quoteLocationProductId(s) for later use
                                    if (
                                        !string.IsNullOrEmpty(item_BB.CompanyID)
                                        && item_BB.CompanyID.Contains(
                                            "grt",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                        && item_BB.CompanyID.Contains(
                                            "g360",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                    {
                                        var _objPublishBBG360 =
                                            new ConnectedToFiberBroadbandG360Event()
                                            {
                                                QuoteRequestLocationId = item_BB
                                                    .location
                                                    .QuoteRequestLocationID,

                                                QuoteRequestId = item_BB.QuoteRequestID,
                                                CompanyID = item_BB.CompanyID,
                                                QuoteBusinessUnit = item_BB.QuoteBusinessUnit,
                                                QuoteCurrencyType = item_BB.QuoteCurrencyType,
                                                QuoteRequestLocationProductIds = new List<int>(),
                                                Locations = new NetworkIntelligenceApiV6Location()
                                                {
                                                    City = item_BB.location.city,
                                                    State = item_BB.location.state,
                                                    Street = item_BB.location.street,
                                                    Street2 = item_BB.location.street2,
                                                    Zip = item_BB.location.zip,
                                                    Country = item_BB.location.country,
                                                    CountryName = item_BB.location.countryName,
                                                    UploadCircuitSpeedinMbps =
                                                        item_BB.product.UploadCircuitSpeedinMbps
                                                        ?? "",
                                                    IPQty = item_BB.product.IpQuantity ?? "",
                                                },
                                            };

                                        //Add BB products to location
                                        foreach (var item in quoteServicableDbContext_BB)
                                        {
                                            _objPublishBBG360.QuoteRequestLocationProductIds.Add(
                                                item.product.QuoteRequestLocationProductId
                                            );
                                        }

                                        var provider = await _sendEndpointProvider.GetSendEndpoint(
                                            new Uri("queue:" + EventBusConstants.ServiceBBG360Queue)
                                        );
                                        await provider.Send<ConnectedToFiberBroadbandG360Event>(
                                            _objPublishBBG360
                                        );
                                    }
                                    else
                                    {
                                        highPriority = !highPriority;
                                        if (highPriority)
                                        {
                                            var _objPublishBBHP =
                                                new ConnectedToFiberBroadbandHPEvent()
                                                {
                                                    QuoteRequestLocationId = item_BB
                                                        .location
                                                        .QuoteRequestLocationID,

                                                    QuoteRequestId = item_BB.QuoteRequestID,
                                                    CompanyID = item_BB.CompanyID,
                                                    QuoteBusinessUnit = item_BB.QuoteBusinessUnit,
                                                    QuoteCurrencyType = item_BB.QuoteCurrencyType,
                                                    QuoteRequestLocationProductIds =
                                                        new List<int>(),
                                                    Locations =
                                                        new NetworkIntelligenceApiV6Location()
                                                        {
                                                            City = item_BB.location.city,
                                                            State = item_BB.location.state,
                                                            Street = item_BB.location.street,
                                                            Street2 = item_BB.location.street2,
                                                            Zip = item_BB.location.zip,
                                                            Country = item_BB.location.country,
                                                            CountryName = item_BB
                                                                .location
                                                                .countryName,
                                                            UploadCircuitSpeedinMbps =
                                                                item_BB
                                                                    .product
                                                                    .UploadCircuitSpeedinMbps ?? "",
                                                            IPQty =
                                                                item_BB.product.IpQuantity ?? "",
                                                        },
                                                };

                                            //Add BB products to location
                                            foreach (var item in quoteServicableDbContext_BB)
                                            {
                                                _objPublishBBHP.QuoteRequestLocationProductIds.Add(
                                                    item.product.QuoteRequestLocationProductId
                                                );
                                            }

                                            var provider =
                                                await _sendEndpointProvider.GetSendEndpoint(
                                                    new Uri(
                                                        "queue:"
                                                            + EventBusConstants.ServiceBBHPQueue
                                                    )
                                                );
                                            await provider.Send<ConnectedToFiberBroadbandHPEvent>(
                                                _objPublishBBHP
                                            );
                                        }
                                        else
                                        {
                                            var _objPublishBB = new ConnectedToFiberBroadbandEvent()
                                            {
                                                QuoteRequestLocationId = item_BB
                                                    .location
                                                    .QuoteRequestLocationID,

                                                QuoteRequestId = item_BB.QuoteRequestID,
                                                CompanyID = item_BB.CompanyID,
                                                QuoteBusinessUnit = item_BB.QuoteBusinessUnit,
                                                QuoteCurrencyType = item_BB.QuoteCurrencyType,
                                                QuoteRequestLocationProductIds = new List<int>(),
                                                Locations = new NetworkIntelligenceApiV6Location()
                                                {
                                                    City = item_BB.location.city,
                                                    State = item_BB.location.state,
                                                    Street = item_BB.location.street,
                                                    Street2 = item_BB.location.street2,
                                                    Zip = item_BB.location.zip,
                                                    Country = item_BB.location.country,
                                                    CountryName = item_BB.location.countryName,
                                                    UploadCircuitSpeedinMbps =
                                                        item_BB.product.UploadCircuitSpeedinMbps
                                                        ?? "",
                                                    IPQty = item_BB.product.IpQuantity ?? "",
                                                },
                                            };

                                            foreach (var item in quoteServicableDbContext_BB)
                                            {
                                                _objPublishBB.QuoteRequestLocationProductIds.Add(
                                                    item.product.QuoteRequestLocationProductId
                                                );
                                            }
                                            var provider =
                                                await _sendEndpointProvider.GetSendEndpoint(
                                                    new Uri(
                                                        "queue:" + EventBusConstants.ServiceBBQueue
                                                    )
                                                );
                                            await provider.Send<ConnectedToFiberBroadbandEvent>(
                                                _objPublishBB
                                            );
                                        }
                                    }
                                }

                                await _repository.UpdateQuoteStatus(
                                    item_BB.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                            #endregion
                        }

                        //2.3 Add Filter for Epik
                        #region Epik

                        var quoteServicableDbContext_Epik = quoteServicableDbContext
                            .Where(p => p.product.ProductType.ToUpper() == "EPIK")
                            .ToList<QuoteServicableDB>();

                        var firstEpik = quoteServicableDbContext_Epik.FirstOrDefault();

                        if (firstEpik != null && firstEpik.OneIntake == true && Shared.IsA3OrDev(firstEpik.CompanyID))
                        {
                            var _objPubplishOneIntakeEpik = new OneIntakeEpikEvent()
                            {
                                QuoteRequestId = firstEpik.QuoteRequestID,
                                QuoteRequestLocationId = firstEpik.location.QuoteRequestLocationID,
                                CompanyID = firstEpik.CompanyID,
                                QuoteBusinessUnit = firstEpik.QuoteBusinessUnit,
                                QuoteCurrencyType = firstEpik.QuoteCurrencyType,
                                QuoteRequestLocationProductIds = new List<int>(),
                                Locations = new List<OneIntakeNetworkIntelligenceApiV6Location>()
                            };

                            foreach (var epikItem in quoteServicableDbContext_Epik)
                            {
                                _objPubplishOneIntakeEpik.QuoteRequestLocationProductIds.Add(epikItem.product.QuoteRequestLocationProductId);

                                _objPubplishOneIntakeEpik.Locations.Add(
                                    new OneIntakeNetworkIntelligenceApiV6Location()
                                    {
                                        QuoteRequestLocationProductId = epikItem.product.QuoteRequestLocationProductId,
                                        Street = epikItem.location.street,
                                        Street2 = epikItem.location.street2,
                                        City = epikItem.location.city,
                                        State = epikItem.location.state,
                                        Zip = epikItem.location.zip,
                                        Country = epikItem.location.country,
                                        CountryName = epikItem.location.countryName,
                                        vendor = epikItem.product.ProductVendor,
                                        Term = epikItem.product.Term,
                                        IPQty = epikItem.product.IpQuantity ?? "",
                                        AccessType = epikItem.product.AccessType,
                                        ProductCodeDesc = epikItem.product.ProductCodeDesc,
                                        DownloadCircuitSpeedinMbps = epikItem.product.DownloadCircuitSpeedinMbps,
                                        UploadCircuitSpeedinMbps = epikItem.product.UploadCircuitSpeedinMbps
                                    }
                                );
                            }

                            var provider = await _sendEndpointProvider.GetSendEndpoint(
                                        new Uri("queue:" + EventBusConstants.OneIntakeEpikQueue)
                                    );
                            await provider.Send<OneIntakeEpikEvent>(_objPubplishOneIntakeEpik);
                        }
                        else if (firstEpik != null && firstEpik.OneIntake == false)
                        {
                            foreach (var epikItem in quoteServicableDbContext_Epik)
                            {
                                if (!float.TryParse(epikItem.product.IpQuantity, out float ipQuantity))
                                {
                                    // No Ip quantity / NO-OP
                                }
                                var _objPublishEpik = new EpikEvent()
                                {
                                    QuoteRequestLocationId = epikItem.location.QuoteRequestLocationID,

                                    QuoteRequestId = epikItem.QuoteRequestID,
                                    CompanyID = epikItem.CompanyID,
                                    QuoteBusinessUnit = epikItem.QuoteBusinessUnit,
                                    QuoteCurrencyType = epikItem.QuoteCurrencyType,
                                    QuoteRequestLocationProductId = epikItem
                                        .product
                                        .QuoteRequestLocationProductId,
                                    AccessType = epikItem.product.AccessType ?? "",
                                    IpType = epikItem.product.IpType,
                                    IpQuantity = ipQuantity,
                                    ProductCodeDesc = epikItem.product.ProductCodeDesc ?? "",
                                    Term = epikItem.product.Term ?? "",
                                    Locations = new NetworkIntelligenceApiV6Location()
                                    {
                                        City = epikItem.location.city,
                                        State = epikItem.location.state,
                                        Street = epikItem.location.street,
                                        Street2 = epikItem.location.street2,
                                        Zip = epikItem.location.zip,
                                        Country = epikItem.location.country,
                                        CountryName = epikItem.location.countryName,
                                        UploadCircuitSpeedinMbps =
                                            epikItem.product.UploadCircuitSpeedinMbps ?? "",
                                        IPQty = epikItem.product.IpQuantity ?? "",
                                    },
                                };

                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.EpikQueue)
                                );
                                await provider.Send<EpikEvent>(_objPublishEpik);
                                await _repository.UpdateQuoteStatus(
                                    epikItem.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                        }                           

                        #endregion

                        //2.4 Add Filter for Equipment & GUARDIAN
                        #region Access Equipment

                        var quoteServicableDbContext_Equp = quoteServicableDbContext
                            .Where(p =>
                                p.product.ProductType.ToUpper() == "EQUIPMENT"
                                || p.product.ProductType.ToUpper() == "GUARDIAN"
                            )
                            .ToList<QuoteServicableDB>();

                        foreach (var item in quoteServicableDbContext_Equp)
                        {
                            ServiceAvailabilityRequestEvent _objPublish =
                                new ServiceAvailabilityRequestEvent()
                                {
                                    QuoteRequestId = item.QuoteRequestID,
                                    CompanyID = item.CompanyID,
                                    QuoteRequestLocationId = item.location.QuoteRequestLocationID,
                                    QuoteRequestLocationProductId =
                                        item.product.QuoteRequestLocationProductId,
                                    QuoteBusinessUnit = item.QuoteBusinessUnit,
                                    Product = item.product,
                                };
                            //Now Publish
                            var provider = await _sendEndpointProvider.GetSendEndpoint(
                                new Uri("queue:" + EventBusConstants.ServiceEqupimentQueue)
                            );
                            await provider.Send<ServiceAvailabilityRequestEvent>(_objPublish);
                            await _repository.UpdateQuoteStatus(
                                item.QuoteRequestID,
                                QuoteLevelStatus.PendingPrequalification.ToString()
                            );
                        }

                        #endregion

                        //2.5 Add Filter to get POTS Standalone
                        #region POTS Process
                        var quoteServicableDbContext_POTS = quoteServicableDbContext
                            .Where(p => p.product.ProductType.ToUpper() == "POTS")
                            .ToList<QuoteServicableDB>();

                        if (
                            quoteServicableDbContext_POTS != null
                            && quoteServicableDbContext_POTS.Count >= 1
                        )
                        {
                            foreach (var item_POTS in quoteServicableDbContext_POTS)
                            {
                                ServiceAvailabilityPOTSRequestEvent _objPublishPOTS =
                                    new ServiceAvailabilityPOTSRequestEvent()
                                    {
                                        QuoteRequestLocationId = item_POTS
                                            .location
                                            .QuoteRequestLocationID,
                                        QuoteRequestId = item_POTS.QuoteRequestID,
                                        CompanyID = item_POTS.CompanyID,
                                        QuoteBusinessUnit = item_POTS.QuoteBusinessUnit,
                                        QuoteCurrencyType = item_POTS.QuoteCurrencyType,
                                        QuoteRequestLocationProductId = item_POTS
                                            .product
                                            .QuoteRequestLocationProductId,
                                        QuoteLocationState = item_POTS.location.state,
                                        QuoteRequestLocationPhoneNumber = item_POTS.location.npanxx,
                                        productFamily = item_POTS.product.ProductFamily,
                                        ProductType = item_POTS.product.ProductType,
                                        productDescription = item_POTS.product.ProductDesc,
                                        term = item_POTS.product.Term,
                                        vendor = item_POTS.product.ProductVendor,
                                    };
                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.ServicePOTSQueue)
                                );
                                await provider.Send<ServiceAvailabilityPOTSRequestEvent>(
                                    _objPublishPOTS
                                );
                                await _repository.UpdateQuoteStatus(
                                    item_POTS.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                        }
                        #endregion

                        //2.6 Add Filter to get GRID Standalone
                        if (AllowProcessProduct)
                        {
                            #region GRID standalone Process
                            var quoteServicableDbContext_GRID = quoteServicableDbContext
                                .Where(p => p.product.ProductType.ToUpper() == "GRID")
                                .ToList<QuoteServicableDB>();

                            if (
                                quoteServicableDbContext_GRID != null
                                && quoteServicableDbContext_GRID.Count >= 1
                            )
                            {
                                var item_GRID = quoteServicableDbContext_GRID.FirstOrDefault();

                                //Now Publish to grid-Queue  : Single Location but contains quoteLocationProductId for later use
                                var _objPublishGRID = new ConnectedToFiberGridEvent()
                                {
                                    QuoteRequestLocationId = item_GRID
                                        .location
                                        .QuoteRequestLocationID,
                                    QuoteRequestId = item_GRID.QuoteRequestID,
                                    CompanyID = item_GRID.CompanyID,
                                    QuoteBusinessUnit = item_GRID.QuoteBusinessUnit,
                                    QuoteRequestLocationProductIds = new List<int>(),
                                    Locations = new NetworkIntelligenceApiV6Location()
                                    {
                                        City = item_GRID.location.city,
                                        State = item_GRID.location.state,
                                        Street = item_GRID.location.street,
                                        Zip = item_GRID.location.zip,
                                        UploadCircuitSpeedinMbps =
                                            item_GRID.product.UploadCircuitSpeedinMbps ?? "",
                                        IPQty = item_GRID.product.IpQuantity ?? "",
                                    },
                                    GridConsumer = item_GRID.location.GridConfirmed,
                                    AccessType = item_GRID.product.AccessType,
                                    OneIntake = item_GRID.OneIntake
                                };

                                foreach (var item in quoteServicableDbContext_GRID)
                                {
                                    _objPublishGRID.QuoteRequestLocationProductIds.Add(
                                        item.product.QuoteRequestLocationProductId
                                    );                                    
                                }
                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.ServiceGridQueue)
                                );
                                await provider.Send<ConnectedToFiberGridEvent>(_objPublishGRID);

                                await _repository.UpdateQuoteStatus(
                                    item_GRID.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                            #endregion
                        }

                        //2.7 Add Filter to get ProductFamily=Voip - Epots, hbpx, business sip, Operator contract MS Team
                        #region VOIP - ePOTS Process
                        var quoteServicableDbContext_voip = quoteServicableDbContext
                            .Where(p =>
                                !string.IsNullOrEmpty(p.product.ProductFamily)
                                && p.product.ProductFamily.ToUpper() == "VOIP"
                                && p.product.ProductType.ToUpper() != "EQUIPMENT"
                            )
                            .ToList<QuoteServicableDB>();

                        if (
                            quoteServicableDbContext_voip != null
                            && quoteServicableDbContext_voip.Count >= 1
                        )
                        {
                            foreach (var item in quoteServicableDbContext_voip)
                            {
                                ServiceAvailabilityRequestEvent _objPublishVOIP =
                                    new()
                                    {
                                        QuoteRequestId = item.QuoteRequestID,
                                        CompanyID = item.CompanyID,
                                        QuoteBusinessUnit = item.QuoteBusinessUnit,
                                        QuoteRequestLocationId =
                                            item.location.QuoteRequestLocationID,
                                        QuoteRequestLocationProductId =
                                            item.product.QuoteRequestLocationProductId,

                                        Product = item.product,
                                    };
                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.ServiceVoipQueue)
                                );
                                await provider.Send<ServiceAvailabilityRequestEvent>(
                                    _objPublishVOIP
                                );
                                await _repository.UpdateQuoteStatus(
                                    item.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                        }
                        #endregion

                        //2.8 Add Filter to get Mobility Standalone
                        #region Mobility Process
                        var quoteServicableDbContext_Mobility = quoteServicableDbContext
                            .Where(p => p.product.ProductType.ToUpper() == "MOBILITY")
                            .ToList<QuoteServicableDB>();

                        if (
                            quoteServicableDbContext_Mobility != null
                            && quoteServicableDbContext_Mobility.Count >= 1
                        )
                        {
                            foreach (var item in quoteServicableDbContext_Mobility)
                            {
                                ServiceAvailabilityRequestEvent _objPublishMobility =
                                    new()
                                    {
                                        QuoteRequestId = item.QuoteRequestID,
                                        CompanyID = item.CompanyID,
                                        QuoteBusinessUnit = item.QuoteBusinessUnit,
                                        QuoteCurrencyType = item.QuoteCurrencyType,
                                        QuoteRequestLocationId =
                                            item.location.QuoteRequestLocationID,
                                        QuoteRequestLocationProductId =
                                            item.product.QuoteRequestLocationProductId,
                                        Product = item.product,
                                    };

                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.ServiceMobilityQueue)
                                );
                                await provider.Send<ServiceAvailabilityRequestEvent>(
                                    _objPublishMobility
                                );
                                await _repository.UpdateQuoteStatus(
                                    item.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                        }
                        #endregion

                        //2.9 Add Filter to get VOC Standalone
                        if (AllowProcessProduct)
                        {
                            #region VOC standalone Process
                            var quoteServicableDbContext_VOC = quoteServicableDbContext
                                .Where(p => p.product.ProductType.ToUpper() == "VOC")
                                .ToList<QuoteServicableDB>();

                            if (
                                quoteServicableDbContext_VOC != null
                                && quoteServicableDbContext_VOC.Count >= 1
                            )
                            {
                                var item_VOC = quoteServicableDbContext_VOC.FirstOrDefault();

                                //Now Publish to grid-Queue  : Single Location but contains quoteLocationProductId for later use
                                var _objPublishVOC = new ConnectedToFiberBroadbandEvent()
                                {
                                    QuoteRequestLocationId = item_VOC
                                        .location
                                        .QuoteRequestLocationID,
                                    QuoteRequestId = item_VOC.QuoteRequestID,
                                    CompanyID = item_VOC.CompanyID,
                                    QuoteBusinessUnit = item_VOC.QuoteBusinessUnit,
                                    QuoteRequestLocationProductIds = new List<int>(),
                                    Locations = new NetworkIntelligenceApiV6Location()
                                    {
                                        City = item_VOC.location.city,
                                        State = item_VOC.location.state,
                                        Street = item_VOC.location.street,
                                        Zip = item_VOC.location.zip,
                                        UploadCircuitSpeedinMbps =
                                            item_VOC.product.UploadCircuitSpeedinMbps ?? "",
                                        IPQty = item_VOC.product.IpQuantity ?? "",
                                    },
                                };

                                foreach (var item in quoteServicableDbContext_VOC)
                                {
                                    _objPublishVOC.QuoteRequestLocationProductIds.Add(
                                        item.product.QuoteRequestLocationProductId
                                    );
                                }
                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.ServiceVOCQueue)
                                );
                                await provider.Send<ConnectedToFiberBroadbandEvent>(_objPublishVOC);

                                await _repository.UpdateQuoteStatus(
                                    item_VOC.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                            #endregion
                        }

                        //2.10 Edgeboot
                        #region Edgoeboot process
                        var quoteServicableDbContext_Edgeboot = quoteServicableDbContext
                            .Where(p => p.product.ProductType.ToUpper() == "EDGEBOOT")
                            .ToList<QuoteServicableDB>();

                        if (
                            quoteServicableDbContext_Edgeboot != null
                            && quoteServicableDbContext_Edgeboot.Count >= 1
                        )
                        {
                            foreach (var item in quoteServicableDbContext_Edgeboot)
                            {
                                ServiceAvailabilityRequestEvent _objPublishEdgeboot =
                                    new()
                                    {
                                        QuoteRequestId = item.QuoteRequestID,
                                        CompanyID = item.CompanyID,
                                        QuoteBusinessUnit = item.QuoteBusinessUnit,
                                        QuoteRequestLocationId =
                                            item.location.QuoteRequestLocationID,
                                        QuoteRequestLocationProductId =
                                            item.product.QuoteRequestLocationProductId,

                                        Product = item.product,
                                    };

                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.EdgeBootQueue)
                                );
                                await provider.Send<ServiceAvailabilityRequestEvent>(
                                    _objPublishEdgeboot
                                );
                                await _repository.UpdateQuoteStatus(
                                    item.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                        }
                        #endregion

                        //2.11 Add Filter to get Managed Starlink
                        #region Managed Starlink Process
                        var quoteServicableDbContext_Starlink = quoteServicableDbContext
                            .Where(p =>
                                p.product.ProductType?.ToUpper() == "MANAGED STARLINK"
                                || p.product.ProductFamily?.ToUpper() == "MANAGED STARLINK"
                            )
                            .ToList<QuoteServicableDB>();

                        if (
                            quoteServicableDbContext_Starlink != null
                            && quoteServicableDbContext_Starlink.Count >= 1
                        )
                        {
                            foreach (var item in quoteServicableDbContext_Starlink)
                            {
                                ServiceAvailabilityRequestEvent _objPublishManagedStarlink =
                                    new()
                                    {
                                        QuoteRequestId = item.QuoteRequestID,
                                        CompanyID = item.CompanyID,
                                        QuoteBusinessUnit = item.QuoteBusinessUnit,
                                        QuoteRequestLocationId =
                                            item.location.QuoteRequestLocationID,
                                        QuoteRequestLocationProductId =
                                            item.product.QuoteRequestLocationProductId,
                                        Product = item.product,
                                    };

                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.ManagedStarlinkQueue)
                                );
                                await provider.Send<ServiceAvailabilityRequestEvent>(
                                    _objPublishManagedStarlink
                                );
                                await _repository.UpdateQuoteStatus(
                                    item.QuoteRequestID,
                                    QuoteLevelStatus.PendingPrequalification.ToString()
                                );
                            }
                        }
                        #endregion
                    }
                }
                _logger.LogInformation(
                    "Address Standardize Event consumed successfully. size:{0}",
                    _list.Count
                );
            }
            catch (Exception ex)
            {
                APM.transactionCaptureException(transaction, ex);

                // unhandled exception.
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
            }
            finally
            {
                APM.endTransaction(transaction);
            }
        }

        /// <summary>
        /// This static method is used to awaken downstream APIs if they have been idle for more than 20 minutes.
        /// </summary>
        /// <param name="_logger">An instance of ILogger used for logging any information or exceptions that occur during the execution of this method.</param>
        /// <remarks>
        /// The method first checks if the last call timestamp is null, if it is, it sets the last call timestamp to the current time and calls the health check APIs.
        /// If the last call timestamp is not null, it checks if the elapsed time since the last call is greater than 20 minutes. If it is, it resets the last call timestamp to the current time, restarts the stopwatch and calls the health check APIs.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<AddressResponseEventConsumer> _logger)
        {
            if (lastCallTimeStamp == null)
            {
                lastCallTimeStamp = DateTime.Now;
                callHealthCheckAPIS(_logger);
            }
            // great than 20 min  awaken APIs
            // _logger.LogInformation("Stop Watch Elapsed MS - " + stopWatch.ElapsedMilliseconds);
            // 60*1000 = 60000 ms = 1 min * 20 = 20 minutes.
            if (stopWatch.ElapsedMilliseconds > ((20) * (1000) * (60)))
            {
                lastCallTimeStamp = DateTime.Now;
                stopWatch.Restart();
                callHealthCheckAPIS(_logger);
            }
        }

        /// <summary>
        /// This method is used to call the health check APIs for all dependencies. It logs the start of the call, makes a GET request to the health check endpoint of each dependency, and logs the result of the call.
        /// </summary>
        /// <param name="_logger">An instance of ILogger&lt;AddressResponseEventConsumer&gt; used for logging information and critical errors.</param>
        /// <remarks>
        /// This method iterates over all the keys in the Dependencies dictionary. For each key, it logs the start of the call, creates a RestClient with the URL of the dependency, and makes a GET request to the "hc" endpoint of the dependency. If the status code of the response is OK, it logs a success message. Otherwise, it logs an error message. If an exception is thrown during the process, it logs a critical error message with the exception message.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is an error making the GET request to the health check endpoint of a dependency.</exception>
        static void callHealthCheckAPIS(ILogger<AddressResponseEventConsumer> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation(
                        "Starting call to awaken- " + key + " " + Dependencies[key]
                    );

                    var client = new RestClient(Dependencies[key]);
                    var restRequest = new RestRequest("hc", Method.Get);

                    var restResponse = client.ExecuteAsync(restRequest);
                    var restResult = restResponse.Result;

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        //success waking worked
                        _logger.LogInformation("Success awaken - " + key + " " + Dependencies[key]);
                    }
                    else
                    {
                        _logger.LogInformation(
                            "error calling awaken - " + key + " " + Dependencies[key]
                        );
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogCritical("Error with awaken call ", e.Message.ToString());
            }
        }
    }
}
