namespace Visibeam.Domain.Events;

public enum Channel : short
{
    Unknown = 0,
    Direct = 1,
    PaidAds = 2,
    Referral = 3,
    Affiliate = 4,
    Sms = 5,
    Assistant = 6,
    OrganicSearch = 7,
    PaidSearch = 8,
    OrganicSocial = 9,
    PaidSocial = 10,
    Email = 11,
    OrganicShopping = 12,
    PaidShopping = 13,
    OrganicVideo = 14,
    PaidVideo = 15,
}
