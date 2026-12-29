using System;
using System.Collections.Generic;

namespace CurrencyConverterApp.Models
{
    public class DailyRatesArchive
    {
        public string BaseCurrency { get; set; } = "USD";
        public string Date { get; set; }
        public Dictionary<string, decimal> Rates { get; set; } = new Dictionary<string, decimal>();
    }

    public abstract class BaseEntity
    {
        public string Id { get; protected set; }
        public DateTime CreatedAt { get; protected set; }

        protected BaseEntity(string id)
        {
            Id = id;
            CreatedAt = DateTime.Now;
        }

        public abstract string GetSummary();
    }

    public class CurrencyItem : BaseEntity
    {
        private decimal _rateToUsd;

        public string Code { get; }
        public string ArabicName { get; }

        public decimal RateToUsd
        {
            get => _rateToUsd;
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(RateToUsd), "سعر الصرف يجب أن يكون أكبر من صفر.");
                _rateToUsd = value;
            }
        }

        public CurrencyItem(string code, string arabicName, decimal rateToUsd) : base(code)
        {
            Code = code;
            ArabicName = arabicName;
            RateToUsd = rateToUsd;
        }

        public override string GetSummary() => $"{ArabicName} ({Code}) - {RateToUsd:0.####}";
    }

    public class FavoritePair : BaseEntity
    {
        public string FromCurrency { get; }
        public string ToCurrency { get; }

        public FavoritePair(string fromCurrency, string toCurrency)
            : base($"{fromCurrency}->{toCurrency}")
        {
            FromCurrency = fromCurrency;
            ToCurrency = toCurrency;
        }

        public override string GetSummary() => $"{FromCurrency} → {ToCurrency}";
    }

    public class ConversionResult
    {
        public string FromCurrency { get; set; }
        public string ToCurrency { get; set; }
        public decimal Amount { get; set; }
        public decimal ConvertedAmount { get; set; }
        public decimal EffectiveRate { get; set; }
        public string RateDate { get; set; }
    }
}