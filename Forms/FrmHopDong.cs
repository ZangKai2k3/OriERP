using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Services;

namespace OriERP.Forms
{
    internal sealed class FrmHopDong : Form
    {
        private readonly RentalRepository rentals;
        private readonly int id;
        private readonly DataTable report;
        private readonly ContractPdfService service = new ContractPdfService();
        private readonly PictureBox preview;
        private readonly Label pageLabel;
        private readonly Button previous, next;
        private readonly int pages;
        private int page;

        public FrmHopDong(RentalRepository rentals, int id)
        {
            this.rentals = rentals;
            this.id = id;
            report = rentals.DocHopDong(id);
            pages = service.SoTrang(report);
            Ui.ThietLapHopThoai(this, "Hợp đồng · " + report.Rows[0]["MaPhieu"], 960, 730);
            var layout = Ui.TaoBoCucDoc();
            layout.Padding = new Padding(14);
            previous = Ui.TaoNut("Trang trước", (s, e) => Ui.ThucHienAnToan(() => XemTrang(page - 1)));
            next = Ui.TaoNut("Trang sau", (s, e) => Ui.ThucHienAnToan(() => XemTrang(page + 1)));
            pageLabel = Ui.TaoNhan("");
            var save = Ui.TaoNut("Lưu PDF", (s, e) => Ui.ThucHienAnToan(LuuPdf));
            var print = Ui.TaoNut("In giấy", (s, e) => Ui.ThucHienAnToan(InGiay));
            var close = Ui.TaoNut("Đóng", (s, e) => Close());
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(previous, next, pageLabel, save, print, close));
            preview = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Gainsboro };
            Ui.ThemHang(layout, preview, true);
            Controls.Add(layout);
            CancelButton = close;
            Disposed += (s, e) => { Ui.ThayAnh(preview, null); report.Dispose(); };
            XemTrang(0);
        }

        private void XemTrang(int trang)
        {
            if (trang < 0 || trang >= pages) return;
            Ui.ThayAnh(preview, service.XemTrang(report, trang));
            page = trang;
            pageLabel.Text = "Trang " + (page + 1) + "/" + pages;
            previous.Enabled = page > 0;
            next.Enabled = page + 1 < pages;
        }

        private void LuuPdf()
        {
            using (var destination = new SaveFileDialog
            {
                Title = "Lưu hợp đồng PDF", Filter = "Tệp PDF (*.pdf)|*.pdf",
                FileName = "Hop-dong-" + report.Rows[0]["MaPhieu"] + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".pdf",
                DefaultExt = "pdf", AddExtension = true, OverwritePrompt = true, RestoreDirectory = true
            })
            {
                if (destination.ShowDialog(this) != DialogResult.OK) return;
                if (!String.Equals(Path.GetExtension(destination.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Tên tệp hợp đồng phải có đuôi .pdf.");
                rentals.XuatHopDong(id, report, "PDF", () => service.Luu(report, destination.FileName));
                Ui.ThongBao("Đã lưu hợp đồng PDF tại\r\n" + destination.FileName);
            }
        }

        private void InGiay()
        {
            using (var document = new PrintDocument())
            using (var dialog = new PrintDialog { Document = document, UseEXDialog = true })
            {
                document.DocumentName = "Hợp đồng " + report.Rows[0]["MaPhieu"];
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                foreach (PaperSize paper in document.PrinterSettings.PaperSizes)
                    if (paper.Kind == PaperKind.A4) { document.DefaultPageSettings.PaperSize = paper; break; }
                document.DefaultPageSettings.Landscape = false;
                document.DefaultPageSettings.Margins = new Margins(20, 20, 20, 20);
                int trang = 0;
                document.PrintPage += (s, e) =>
                {
                    using (var image = service.XemTrang(report, trang++))
                    {
                        var bounds = e.MarginBounds;
                        float scale = Math.Min((float)bounds.Width / image.Width, (float)bounds.Height / image.Height);
                        float width = image.Width * scale;
                        float height = image.Height * scale;
                        e.Graphics.DrawImage(image, bounds.Left + (bounds.Width - width) / 2,
                            bounds.Top + (bounds.Height - height) / 2, width, height);
                    }
                    e.HasMorePages = trang < pages;
                };
                rentals.XuatHopDong(id, report, document.PrinterSettings.PrinterName, document.Print);
            }
        }
    }
}
