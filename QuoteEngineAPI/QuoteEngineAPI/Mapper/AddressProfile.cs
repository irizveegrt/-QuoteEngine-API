using AutoMapper;
using Core;
using EventBus.Messages.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QuoteEngineAPI.Mapper
{
	public class AddressProfile : Profile
	{
		public AddressProfile()
		{
			CreateMap<AddressEventList, AddressStandardizeEventList>().ReverseMap();
		}

		//public AddressProfile()
		//{
		//	CreateMap<AddressEvent, AddressStandardizeEvent>().ReverseMap();
		//}
	}
}
