using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;

namespace Atlas.Tests;

public class StoreRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 26);

    [Theory]
    [InlineData("2026-06-10", "2026-07-10")]
    [InlineData("2026-12-14", "2027-01-14")]
    [InlineData("2026-12-15", "2026-12-30")]
    [InlineData("2027-01-06", "2027-01-21")]
    [InlineData("2027-01-07", "2027-02-07")]
    public void Layaway_lasts_a_month_or_15_days_at_christmas(string from, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), StoreRules.LayawayExpiry(DateOnly.Parse(from)));

    [Fact]
    public void Voucher_money_is_spent_from_the_one_that_expires_first()
    {
        var later = Voucher(100, 30);
        var sooner = Voucher(50, 5);
        var expired = Voucher(500, -1);

        var spent = StoreRules.Spend(new[] { later, sooner, expired }, 70, Today);

        Assert.NotNull(spent);
        Assert.Equal(0, sooner.RemainingAmount);
        Assert.Equal(VoucherStatus.Consumed, sooner.Status);
        Assert.Equal(80, later.RemainingAmount);
        Assert.Equal(VoucherStatus.PartiallyUsed, later.Status);
        Assert.Equal(500, expired.RemainingAmount);
    }

    [Fact]
    public void Nothing_changes_when_the_voucher_is_not_enough()
    {
        var voucher = Voucher(40, 10);

        Assert.Null(StoreRules.Spend(new[] { voucher }, 41, Today));
        Assert.Equal(40, voucher.RemainingAmount);
    }

    [Theory]
    [InlineData("254", 254)]
    [InlineData("JOB-000254", 254)]
    [InlineData(" job000254 ", 254)]
    [InlineData("JOB-", null)]
    [InlineData("-3", null)]
    public void Label_codes_can_be_typed_short_or_full(string text, int? expected) =>
        Assert.Equal(expected, StoreRules.PieceId(text));

    [Fact]
    public void Exchanges_are_allowed_for_14_days() =>
        Assert.Equal(new DateOnly(2027, 1, 9), StoreRules.ExchangeUntil(Today));

    [Fact]
    public void Rent_is_split_over_the_days_left_counting_today()
    {
        Assert.Equal(1000, StoreRules.PerDay(5000, new DateOnly(2026, 12, 27)));
        Assert.Equal(34, StoreRules.PerDay(100, new DateOnly(2027, 2, 26)));
        Assert.Equal(0, StoreRules.PerDay(-50, new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void Store_day_starts_at_mexico_city_midnight()
    {
        var start = StoreRules.StartUtc(Today);
        Assert.Equal(Today, StoreRules.ToStoreDate(start));
        Assert.Equal(Today.AddDays(-1), StoreRules.ToStoreDate(start.AddSeconds(-1)));
        Assert.Equal("12:00 am", StoreRules.Time(start));
    }

    [Fact]
    public void Cash_fund_shortage_and_plurals()
    {
        Assert.Equal(200, StoreRules.FundShort(300));
        Assert.Equal(0, StoreRules.FundShort(800));
        Assert.Equal("1 prenda", StoreRules.Count(1, "prenda", "prendas"));
        Assert.Equal("0 prendas", StoreRules.Count(0, "prenda", "prendas"));
    }

    [Fact]
    public void Too_many_wrong_passwords_must_wait()
    {
        var limiter = new Atlas.Services.AttemptLimiter(TimeProvider.System);

        // Veinte peticiones a la vez: solo pasan cinco
        var passed = 0;
        Parallel.For(0, 20, _ => { if (limiter.Begin("caja") > 0) Interlocked.Increment(ref passed); });

        Assert.Equal(5, passed);
        Assert.Equal(15, limiter.MinutesLeft("CAJA"));
        limiter.Reset("caja");
        Assert.Equal(0, limiter.MinutesLeft("caja"));
    }

    [Fact]
    public void Next_saturday_is_never_today() =>
        Assert.Equal(new DateOnly(2027, 1, 2), StoreRules.NextSaturday(Today));

    private static Voucher Voucher(decimal amount, int days) => new()
    {
        OriginalAmount = amount,
        RemainingAmount = amount,
        ExpirationDate = StoreRules.FromDate(Today.AddDays(days)),
        Status = VoucherStatus.Active
    };
}
