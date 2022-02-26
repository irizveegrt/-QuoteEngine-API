using AutoMapper;
using Domain.Models;
using EventBus.Messages.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QuoteEngineAPI.Mapper
{
    public class RequestMapper : Profile
    {
        public RequestMapper()
        {
            //CreateMap<QuoteServicableDB, MSDIARequest>()
            //    .ForMember(dest => dest.locations, act => act.)
        }
    }
}
