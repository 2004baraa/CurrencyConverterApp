using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using CurrencyConverterApp.Models;

namespace CurrencyConverterApp.Services
{
    public interface IRateArchiveService
    {
        List<string> GetAvailableDates();
        DailyRatesArchive LoadArchiveByDate(string date);
    }

    public interface IConversionService
    {
        ConversionResult Convert(decimal amount, string fromCode, string toCode, DailyRatesArchive archive);
    }

    public interface IFavoritesService
    {
        IReadOnlyList<FavoritePair> GetFavorites();
        bool AddFavorite(string fromCode, string toCode);
        bool RemoveFavorite(string pairId);
    }

    public class JsonArchiveService : IRateArchiveService
    {
        private readonly string _dataFolder;

        public JsonArchiveService()
        {
            _dataFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
        }

        public List<string> GetAvailableDates()
        {
            return new List<string>
            {
                "2026-12-01",
                "2026-12-02",
                "2026-12-03",
                "2026-12-04",
                "2026-12-05"
            };
        }

        public DailyRatesArchive LoadArchiveByDate(string date)
        {
            string filePath = Path.Combine(_dataFolder, $"rates_{date}.json");
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"ملف الأسعار غير موجود للتاريخ: {date}", filePath);

            string json = File.ReadAllText(filePath);
            var archive = JsonConvert.DeserializeObject<DailyRatesArchive>(json);
            if (archive == null || archive.Rates == null || archive.Rates.Count == 0)
                throw new InvalidDataException($"بيانات JSON غير صالحة في الملف: {filePath}");

            return archive;
        }
    }

    public class ConversionService : IConversionService
    {
        public ConversionResult Convert(decimal amount, string fromCode, string toCode, DailyRatesArchive archive)
        {
            if (amount < 0)
                throw new ArgumentException("المبلغ لا يمكن أن يكون سالباً.");

            if (!archive.Rates.TryGetValue(fromCode, out decimal fromRate) ||
                !archive.Rates.TryGetValue(toCode, out decimal toRate))
                throw new KeyNotFoundException("إحدى العملات المختارة غير موجودة في أرشيف اليوم.");

            decimal amountInUsd = fromCode == "USD" ? amount : amount / fromRate;
            decimal converted = toCode == "USD" ? amountInUsd : amountInUsd * toRate;
            decimal effectiveRate = fromCode == "USD" ? toRate : (toCode == "USD" ? 1m / fromRate : toRate / fromRate);

            return new ConversionResult
            {
                FromCurrency = fromCode,
                ToCurrency = toCode,
                Amount = amount,
                ConvertedAmount = Math.Round(converted, 4),
                EffectiveRate = Math.Round(effectiveRate, 6),
                RateDate = archive.Date
            };
        }
    }

    public class HistoricalAnalyticsService
    {
        private readonly IRateArchiveService _archiveService;

        public HistoricalAnalyticsService(IRateArchiveService archiveService)
        {
            _archiveService = archiveService;
        }

        public List<(string Date, decimal RateToUsd)> GetUsdSeries(string currencyCode)
        {
            var result = new List<(string Date, decimal RateToUsd)>();
            foreach (string date in _archiveService.GetAvailableDates())
            {
                var archive = _archiveService.LoadArchiveByDate(date);
                if (archive.Rates.TryGetValue(currencyCode, out decimal rate))
                    result.Add((date, rate));
            }
            return result.OrderBy(x => x.Date).ToList();
        }
    }

    public class SessionFavoritesService : IFavoritesService
    {
        private readonly List<FavoritePair> _favorites = new List<FavoritePair>();

        public IReadOnlyList<FavoritePair> GetFavorites() => _favorites.AsReadOnly();

        public bool AddFavorite(string fromCode, string toCode)
        {
            if (fromCode == toCode) return false;
            string id = $"{fromCode}->{toCode}";
            if (_favorites.Any(f => f.Id == id)) return false;

            _favorites.Add(new FavoritePair(fromCode, toCode));
            return true;
        }

        public bool RemoveFavorite(string pairId)
        {
            var item = _favorites.FirstOrDefault(f => f.Id == pairId);
            if (item == null) return false;
            return _favorites.Remove(item);
        }
    }
}