using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using OriERP.Models;

namespace OriERP.Services
{
    internal sealed class ContractPdfService
    {
        private const int PageWidth = 595;
        private const int PageHeight = 842;
        private const int LinesPerPage = 10;
        private const int Left = 42;
        private const int Right = 553;
        private const string BenChoThue = "Ori - Tiệm thuê đồ Bến Tre";
        private const string NguoiDaiDien = "Huỳnh Đoàn Song Thy";

        public int SoTrang(DataTable rows)
        {
            return (rows.Rows.Count - 1) / LinesPerPage + 2;
        }

        public Bitmap XemTrang(DataTable rows, int page)
        {
            return VeTrang(rows, page, SoTrang(rows) - 1);
        }

        public void Luu(DataTable rows, string path)
        {
            var staging = Path.Combine(Path.GetDirectoryName(path), "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                int pages = SoTrang(rows);
                var encoder = ImageCodecInfo.GetImageEncoders().Single(codec => codec.FormatID == ImageFormat.Jpeg.Guid);
                using (var output = File.Create(staging))
                using (var settings = new EncoderParameters(1))
                {
                    settings.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 94L);
                    var pdf = new PdfDocument(output, pages);
                    for (int page = 0; page < pages; page++)
                    {
                        using (var bitmap = XemTrang(rows, page))
                        using (var jpeg = new MemoryStream())
                        {
                            bitmap.Save(jpeg, encoder, settings);
                            pdf.ThemTrang(bitmap.Size, jpeg);
                        }
                    }
                    pdf.KetThuc();
                }
                if (File.Exists(path)) File.Replace(staging, path, null);
                else File.Move(staging, path);
            }
            finally
            {
                if (File.Exists(staging)) File.Delete(staging);
            }
        }

        private static Bitmap VeTrang(DataTable rows, int page, int itemPages)
        {
            var bitmap = new Bitmap(PageWidth * 3, PageHeight * 3, PixelFormat.Format24bppRgb);
            try
            {
                using (var g = Graphics.FromImage(bitmap))
                using (var style = new KieuTrang())
                {
                    g.Clear(Color.White);
                    g.ScaleTransform(3, 3);
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    var first = rows.Rows[0];
                    g.DrawString("ORI  /  TIỆM THUÊ ĐỒ BẾN TRE", style.Bold, style.Ink, Left, 37);
                    g.DrawString("Mã phiếu " + first["MaPhieu"], style.Bold, style.Ink, Right, 37, style.AlignRight);
                    g.DrawString(page == itemPages ? "Điều khoản thuê" : "Hợp đồng cho thuê trang phục",
                        style.Title, style.Ink, Left, 58);
                    g.DrawLine(style.Rule, Left, 96, Right, 96);
                    if (page == itemPages) VeDieuKhoan(g, style);
                    else VeDanhMuc(g, style, rows, page, itemPages);

                    g.DrawLine(style.Rule, Left, 786, Right, 786);
                    g.DrawString("ORI  /  " + first["MaPhieu"], style.Normal, style.Ink, Left, 796);
                    g.DrawString("Trang " + (page + 1) + " / " + (itemPages + 1),
                        style.Normal, style.Ink, Right, 796, style.AlignRight);
                }
                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        private static void VeDanhMuc(Graphics g, KieuTrang style, DataTable rows, int page, int itemPages)
        {
            var first = rows.Rows[0];
            g.DrawString("Bên A (cho thuê)  " + BenChoThue, style.Bold, style.Ink, Left, 113);
            g.DrawString("Người đại diện  " + NguoiDaiDien, style.Normal, style.Ink, Left, 132);
            g.DrawString("Điểm giao và trả  225C Hoàng Lam, phường An Hội, tỉnh Vĩnh Long", style.Normal, style.Ink, Left, 150);
            g.DrawString("Bên B (thuê)", style.Bold, style.Ink, Left, 175);
            g.DrawString(first.Field<string>("HoTen"), style.Normal, style.Ink, new RectangleF(126, 175, 427, 35));
            string phone = first.Field<string>("SoDienThoai");
            string canCuoc = first.Field<string>("CCCD");
            if (!String.IsNullOrWhiteSpace(phone))
                g.DrawString("Điện thoại  " + phone, style.Normal, style.Ink, Left, 212);
            if (!String.IsNullOrWhiteSpace(canCuoc))
                g.DrawString("CCCD  " + canCuoc, style.Normal, style.Ink, Right, 212, style.AlignRight);
            g.DrawString("Nhận  " + Ngay(first, "NgayThue"), style.Bold, style.Ink, Left, 235);
            g.DrawString("Hạn trả  " + Ngay(first, "NgayTra"), style.Bold, style.Ink, Right, 235, style.AlignRight);
            int? ky = first.Field<int?>("SoKyTinhTien");
            if (ky.HasValue)
                g.DrawString("Số kỳ tính tiền  " + ky.Value + " kỳ 24 giờ", style.Normal, style.Ink, Left, 253);

            int y = 277;
            g.FillRectangle(style.Tint, Left, y, Right - Left, 26);
            g.DrawString("Mã áo", style.Bold, style.Ink, 49, y + 6);
            g.DrawString("Cỡ", style.Bold, style.Ink, 105, y + 6);
            g.DrawString("SL", style.Bold, style.Ink, 148, y + 6, style.AlignRight);
            g.DrawString("Giá cả kỳ", style.Bold, style.Ink, 250, y + 6, style.AlignRight);
            g.DrawString("Thành tiền", style.Bold, style.Ink, 357, y + 6, style.AlignRight);
            g.DrawString("Giá trị đồ", style.Bold, style.Ink, 373, y + 6);
            g.DrawString("Tình trạng khi giao", style.Bold, style.Ink, 442, y + 6);
            y += 26;
            int end = Math.Min(rows.Rows.Count, (page + 1) * LinesPerPage);
            var culture = CultureInfo.GetCultureInfo("vi-VN");
            for (int index = page * LinesPerPage; index < end; index++)
            {
                var row = rows.Rows[index];
                int quantity = row.Field<int>("SoLuong");
                decimal unit = row.Field<decimal>("DonGiaThue");
                g.DrawString(row.Field<string>("MaAo"), style.Normal, style.Ink, 49, y + 6);
                g.DrawString(row.Field<string>("Size"), style.Normal, style.Ink, 105, y + 6);
                g.DrawString(quantity.ToString(culture), style.Normal, style.Ink, 148, y + 6, style.AlignRight);
                g.DrawString(unit.ToString("N0", culture), style.Money, style.Ink, 250, y + 7, style.AlignRight);
                g.DrawString((unit * quantity).ToString("N0", culture), style.Money, style.Ink, 357, y + 7, style.AlignRight);
                g.DrawLine(style.Rule, 373, y + 19, 426, y + 19);
                g.DrawLine(style.Rule, 442, y + 19, 545, y + 19);
                y += 26;
                g.DrawLine(style.Rule, Left, y, Right, y);
            }
            g.DrawString("Đơn vị tiền: VNĐ. Giá trị đồ và tình trạng do hai bên xác nhận khi giao.", style.Normal, style.Ink, Left, y + 9);
            if (page != itemPages - 1) return;

            y += 31;
            var maVoucher = first.Field<string>("MaVoucher");
            if (!String.IsNullOrEmpty(maVoucher))
            {
                g.DrawString("Voucher " + maVoucher + "  ·  Giảm " + Shop.DinhDangTien(first.Field<decimal>("TienGiam")),
                    style.Normal, style.Ink, Right, y, style.AlignRight);
                y += 17;
            }
            g.DrawString("Tiền thuê sau giảm  " + Shop.DinhDangTien(first.Field<decimal>("TongTienThue")),
                style.Bold, style.Ink, Right, y, style.AlignRight);
            g.DrawString("Tiền cọc đã ghi trên phiếu  " + Shop.DinhDangTien(first.Field<decimal>("TienCoc")),
                style.Normal, style.Ink, Right, y + 17, style.AlignRight);
            g.DrawString(Shop.MoTaSoDu(first.Field<decimal>("SoTienConLai")),
                style.Bold, style.Ink, Right, y + 34, style.AlignRight);
            g.DrawString("Ký cược thu riêng (nếu có)  _______________________ VNĐ",
                style.Normal, style.Ink, Left, y + 59);
            g.DrawString("Phụ kiện hoặc biên bản giao kèm theo  ______________________________________________",
                style.Normal, style.Ink, Left, y + 78);
        }

        private static void VeDieuKhoan(Graphics g, KieuTrang style)
        {
            float y = 112;
            y = VeDieu(g, style, y, "1. Đặt lịch, thanh toán và ký cược",
                "Tiệm xác nhận mẫu, cỡ, thời gian và các khoản tiền trước khi khách đặt lịch. Cọc ghi trên phiếu được cấn trừ vào tiền thuê khi thực hiện hợp đồng. Ký cược thu riêng, nếu có, dùng để bảo đảm trả trang phục và được xác nhận bằng chứng từ riêng.");
            y = VeDieu(g, style, y, "2. Đổi lịch và hủy",
                "Hai bên xác nhận bằng tin nhắn hoặc văn bản điều kiện đổi, hủy, không đến nhận và số tiền hoàn trước khi thu cọc. Nếu tiệm không giao được đồ như đã chốt, khách chọn mẫu thay thế hoặc nhận lại khoản đã nộp. Quyền và nghĩa vụ khác thực hiện theo thỏa thuận và pháp luật.");
            y = VeDieu(g, style, y, "3. Bàn giao và bảo quản",
                "Hai bên đối chiếu đồ, phụ kiện, lỗi có sẵn và giá trị từng món khi giao. Khách báo sớm nếu phát hiện lỗi để hai bên cùng đối chiếu. Khách giữ gìn trang phục, tránh giẫm tà và trao đổi với tiệm trước khi sửa hoặc chỉnh cỡ.");
            y = VeDieu(g, style, y, "4. Trả đồ và gia hạn",
                "Khách trả đồ tại điểm ghi trên hợp đồng. Nhu cầu gia hạn được xác nhận bằng văn bản hoặc tin nhắn kèm hạn trả mới và tiền thuê. Phụ phí trả trễ, cách tính và mức trần áp dụng theo thỏa thuận được xác nhận trước. Thiệt hại do trả trễ được đối chiếu theo chứng cứ.");
            y = VeDieu(g, style, y, "5. Hư hỏng, mất đồ và hoàn tiền",
                "Hai bên đối chiếu tình trạng khi trả. Hao mòn tự nhiên được chấp nhận. Phí giặt chuyên dụng, sửa chữa hoặc bồi thường được ghi theo từng món, có căn cứ và thông báo cho khách. Tiệm lập bảng quyết toán từng khoản và hoàn phần tiền còn lại sau khi đối chiếu.");
            y = VeDieu(g, style, y, "6. Thông tin cá nhân và giải quyết tranh chấp",
                "Thông tin khách dùng để xác nhận và thực hiện giao dịch. Tiệm bảo vệ thông tin khách và xử lý theo quy định về dữ liệu cá nhân. Hai bên liên hệ trực tiếp để đối chiếu trước. Khách có quyền khiếu nại hoặc yêu cầu cơ quan có thẩm quyền giải quyết.");
            g.DrawString("Thỏa thuận bổ sung đã xác nhận", style.Bold, style.Ink, Left, y);
            g.DrawString("Điều kiện đổi/hủy  __________________________________________________________________",
                style.Normal, style.Ink, Left, y + 20);
            g.DrawString("Phụ phí trả trễ và mức trần  __________________________________________________________",
                style.Normal, style.Ink, Left, y + 40);
            g.DrawString("Hạn và hình thức hoàn tiền  __________________________________________________________",
                style.Normal, style.Ink, Left, y + 60);

            g.DrawString("Mỗi bên giữ một bản đã xác nhận.", style.Normal, style.Ink, Left, 639);
            g.DrawString("Ký ngày  ______ / ______ / __________", style.Normal, style.Ink, Left, 662);
            g.DrawString("Bên A - Bên cho thuê", style.Bold, style.Ink, Left, 690);
            g.DrawString("Bên B - Bên thuê", style.Bold, style.Ink, 310, 690);
            g.DrawString("Ký, ghi rõ họ tên", style.Normal, style.Ink, Left, 707);
            g.DrawString("Ký, ghi rõ họ tên", style.Normal, style.Ink, 310, 707);
            g.DrawLine(style.Rule, Left, 770, 258, 770);
            g.DrawLine(style.Rule, 310, 770, Right, 770);
        }

        private static float VeDieu(Graphics g, KieuTrang style, float y, string heading, string text)
        {
            g.DrawString(heading, style.Bold, style.Ink, Left, y);
            y += 17;
            var height = g.MeasureString(text, style.Normal, Right - Left).Height;
            g.DrawString(text, style.Normal, style.Ink, new RectangleF(Left, y, Right - Left, height + 2));
            return y + height + 10;
        }

        private static string Ngay(DataRow row, string column)
        {
            return row.Field<DateTime>(column).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private sealed class KieuTrang : IDisposable
        {
            public readonly Font Normal = new Font("Segoe UI", 11, FontStyle.Regular, GraphicsUnit.Pixel);
            public readonly Font Bold = new Font("Segoe UI", 11, FontStyle.Bold, GraphicsUnit.Pixel);
            public readonly Font Money = new Font("Segoe UI", 9, FontStyle.Regular, GraphicsUnit.Pixel);
            public readonly Font Title = new Font("Segoe UI", 25, FontStyle.Bold, GraphicsUnit.Pixel);
            public readonly Brush Ink = new SolidBrush(Color.FromArgb(45, 38, 44));
            public readonly Brush Tint = new SolidBrush(Color.FromArgb(252, 241, 245));
            public readonly Pen Rule = new Pen(Color.FromArgb(205, 195, 199));
            public readonly StringFormat AlignRight = new StringFormat { Alignment = StringAlignment.Far };

            public void Dispose()
            {
                Normal.Dispose();
                Bold.Dispose();
                Money.Dispose();
                Title.Dispose();
                Ink.Dispose();
                Tint.Dispose();
                Rule.Dispose();
                AlignRight.Dispose();
            }
        }

        private sealed class PdfDocument
        {
            private readonly Stream stream;
            private readonly List<long> offsets = new List<long> { 0 };

            public PdfDocument(Stream stream, int pages)
            {
                this.stream = stream;
                Ghi("%PDF-1.4\n");
                stream.Write(new byte[] { 37, 226, 227, 207, 211, 10 }, 0, 6);
                BatDauDoiTuong();
                Ghi("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
                BatDauDoiTuong();
                var children = String.Join(" ", Enumerable.Range(0, pages).Select(page => (3 + page * 3) + " 0 R"));
                Ghi("<< /Type /Pages /Count {0} /Kids [{1}] >>\nendobj\n", pages, children);
            }

            public void ThemTrang(Size size, MemoryStream jpeg)
            {
                int page = offsets.Count;
                BatDauDoiTuong();
                Ghi("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0} {1}] /Resources << /XObject << /Im {2} 0 R >> >> /Contents {3} 0 R >>\nendobj\n",
                    PageWidth, PageHeight, page + 2, page + 1);
                BatDauDoiTuong();
                var commands = String.Format(CultureInfo.InvariantCulture, "q {0} 0 0 {1} 0 0 cm /Im Do Q\n", PageWidth, PageHeight);
                Ghi("<< /Length {0} >>\nstream\n{1}endstream\nendobj\n", commands.Length, commands);
                BatDauDoiTuong();
                Ghi("<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>\nstream\n",
                    size.Width, size.Height, jpeg.Length);
                jpeg.WriteTo(stream);
                Ghi("\nendstream\nendobj\n");
            }

            public void KetThuc()
            {
                long index = stream.Position;
                Ghi("xref\n0 {0}\n0000000000 65535 f \n", offsets.Count);
                for (int i = 1; i < offsets.Count; i++)
                    Ghi("{0:0000000000} 00000 n \n", offsets[i]);
                Ghi("trailer\n<< /Size {0} /Root 1 0 R >>\nstartxref\n{1}\n%%EOF\n", offsets.Count, index);
            }

            private void BatDauDoiTuong()
            {
                int id = offsets.Count;
                offsets.Add(stream.Position);
                Ghi("{0} 0 obj\n", id);
            }

            private void Ghi(string format, params object[] values)
            {
                var data = Encoding.ASCII.GetBytes(String.Format(CultureInfo.InvariantCulture, format, values));
                stream.Write(data, 0, data.Length);
            }
        }
    }
}

