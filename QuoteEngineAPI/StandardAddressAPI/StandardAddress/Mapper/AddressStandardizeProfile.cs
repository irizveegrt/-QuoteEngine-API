using AutoMapper;
using EventBus.Messages.Events;
using StandardAddress.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StandardAddressAPI.Mapper
{
	public class AddressStandardizeProfile : Profile
	{
		public AddressStandardizeProfile()
		{	
			CreateMap<AddressStandardizeEvent, Address>();
			CreateMap<AddressStandardizeEventList, RequestAddress>();
			CreateMap<AddressStandardizeResponseEvent, Address>();
			CreateMap<StandardAddressResponse, AddressStandardizeResponseEvent>();
			CreateMap<AddressStandardizeResponseEventList, List<StandardAddressResponse>>();
            CreateMap<AddressStandardizeEvent, AddressStandardizeResponseEvent>();

            // TODO: resolve to command pattern
            //CreateMap<AddressStandardizeEventList, AddressStandardizeEventList>().ReverseMap();
        }
		//public AddressStandardizeProfile()
		//{
		//	// TODO: resolve to command pattern
		//	CreateMap<AddressStandardizeEvent, AddressStandardizeEvent>().ReverseMap();
		//}
	}
}
