using AutoMapper;
using project.Models;
using project.Models.DTO;

namespace project
{
    public class ProjectProfile : Profile
    {
        public ProjectProfile() 
        {
            CreateMap<UserDTO, User>()
                .ForMember(x => x.PasswordHash, y => y.Ignore())
                .ForMember(x => x.PasswordSalt, y => y.Ignore())
                .ForMember(x => x.Cards, y => y.Ignore());

            CreateMap<CardDTO, Card>()
               .ForMember(x => x.User, y => y.Ignore())
               .ForMember(x => x.Gift, y => y.Ignore());

            CreateMap<SponsorDTO, Sponsor>()
              .ForMember(x => x.Gifts, y => y.Ignore());

            CreateMap<GiftDTO, Gift>()
                .ForMember(x => x.sponsor, y => y.Ignore())
                .ForMember(x => x.Cards, y => y.Ignore());

            CreateMap<Gift, GiftDTO>();
            CreateMap<Card, CardDTO>();
            CreateMap<User, UserDTO>();
            CreateMap<Sponsor, SponsorDTO>();
            CreateMap<RaffleDTO, Raffle>();
            CreateMap<Raffle, RaffleDTO>();
            CreateMap<Card, CardHistoryDTO>()
                 .ForMember(dest => dest.GiftName,
                            opt => opt.MapFrom(src => src.Gift.Name))
                 .ForMember(dest => dest.Quantity,
                            opt => opt.MapFrom(src => 1));
        }
    }
}
