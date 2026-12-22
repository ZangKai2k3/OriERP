using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace OriERP.Models
{
    internal static class Shop
    {
        public static readonly string[] Sizes = { "S", "M", "L", "XL", "2XL", "3XL", "4XL", "5XL" };
        public const decimal MaxMoney = 999999999999999999m;
        private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

        public static int SoKyThue(DateTime batDau, DateTime hanTra)
        {
            long ticks = (hanTra - batDau).Ticks;
            return ticks < 0 ? 0 : Math.Max(1, (int)((ticks + TimeSpan.TicksPerDay - 1) / TimeSpan.TicksPerDay));
        }

        public static string DinhDangTien(decimal amount)
        {
            return amount.ToString("N0", Vietnamese) + " VNĐ";
        }

        public static string MoTaSoDu(decimal amount)
        {
            if (amount < 0) return "Tiền thừa trả lại khách: " + DinhDangTien(-amount);
            if (amount == 0) return "Số tiền còn lại: " + DinhDangTien(0);
            return "Còn phải thu: " + DinhDangTien(amount);
        }

        public static decimal TinhGiamVoucher(decimal tienThue, bool theoPhanTram, decimal giaTri)
        {
            return theoPhanTram
                ? Math.Round(tienThue * giaTri / 100, 0, MidpointRounding.AwayFromZero)
                : Math.Min(tienThue, giaTri);
        }

        public static string ChuanHoaDienThoai(string input)
        {
            if (String.IsNullOrWhiteSpace(input)) return null;
            var number = Regex.Replace(input.Trim(), @"[\s.\-()]", "");
            if (number.StartsWith("+84", StringComparison.Ordinal)) number = "0" + number.Substring(3);
            else if (number.StartsWith("0084", StringComparison.Ordinal)) number = "0" + number.Substring(4);
            if (!Regex.IsMatch(number, @"\A(?:0[35789][0-9]{8}|02[0-9]{9})\z"))
                throw new ArgumentException("Nhập số di động Việt Nam 10 chữ số hoặc số cố định 11 chữ số, bắt đầu bằng 0 hoặc dùng +84.");
            return number;
        }
    }

    internal sealed class Garment
    {
        public int? AoDaiID { get; set; }
        public byte[] Version { get; set; }
        public string MaAo { get; set; }
        public decimal GiaThue { get; set; }
        public DateTime NgayNhap { get; set; }
        public string HinhAnhPath { get; set; }
        public List<SizeStock> Stock { get; private set; }

        public Garment()
        {
            NgayNhap = DateTime.Now;
            Stock = new List<SizeStock>();
        }
    }

    internal sealed class SizeStock
    {
        public string SizeCode { get; set; }
        public int SoLuong { get; set; }
    }

    internal sealed class Customer
    {
        public string CCCD { get; set; }
        public string HoTen { get; set; }
        public string SoDienThoai { get; set; }
        public string FrontPath { get; set; }
        public string BackPath { get; set; }
    }

    internal sealed class RentalLine
    {
        public int AoDaiID { get; set; }
        public string MaAo { get; set; }
        public string HinhAnhPath { get; set; }
        public string SizeCode { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGiaThue { get; set; }
        public int SoKyTinhTien { get; set; }
        public decimal ThanhTien { get { return SoLuong * DonGiaThue * SoKyTinhTien; } }
    }

    internal sealed class RentalDraft
    {
        public Guid RequestId { get; set; }
        public Customer Customer { get; set; }
        public DateTime NgayThue { get; set; }
        public DateTime NgayTraDuKien { get; set; }
        public decimal TienCoc { get; set; }
        public IList<RentalLine> Lines { get; set; }
    }
}
