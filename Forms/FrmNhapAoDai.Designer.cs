using System.Windows.Forms;
using OriERP.Models;

namespace OriERP.Forms
{
    internal sealed partial class FrmNhapAoDai
    {
        private NumericUpDown price;
        private DateTimePicker received;
        private PictureBox photo;
        private NumericUpDown[] stock;

        private void KhoiTaoGiaoDien()
        {
            var title = garment.AoDaiID.HasValue ? "Sửa mẫu áo dài" : "Nhập áo dài";
            Ui.ThietLapHopThoai(this, title, 730, 565);
            var layout = Ui.TaoBoCucDoc();
            Ui.ThemHang(layout, Ui.TaoTieuDe(title));
            var fields = Ui.TaoBangNhap();
            price = Ui.TaoONhapSo(Shop.MaxMoney / DonViGia, 150, tien: true);
            received = Ui.TaoOChonNgay(false);
            photo = Ui.TaoKhungAnh(240, 175);
            Ui.ThemTruongNhap(fields, "Mã áo", Ui.TaoNhan(garment.MaAo + (garment.AoDaiID.HasValue ? "" : " (dự kiến)")));
            Ui.ThemTruongNhap(fields, "Giá thuê 24h *", Ui.TaoNhomDieuKhien(price, Ui.TaoNhan(DonViGia == 1000 ? ".000 VNĐ" : "VNĐ")));
            Ui.ThemTruongNhap(fields, "Ngày nhập", received);
            var details = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = Padding.Empty };
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            details.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            details.Controls.Add(fields, 0, 0);
            details.Controls.Add(Ui.XepDoc(Ui.TaoNhan("Ảnh mẫu"), photo,
                Ui.TaoNut("Chọn ảnh", (s, e) => Ui.ThucHienAnToan(ChonAnhAo))), 1, 0);
            Ui.ThemHang(layout, details);
            Ui.ThemHang(layout, Ui.TaoNhan("Tổng số áo theo kích cỡ"));
            stock = new NumericUpDown[Shop.Sizes.Length];
            var sizes = new TableLayoutPanel
            {
                RowCount = 2, ColumnCount = stock.Length, AutoSize = true, Margin = new Padding(0, 0, 0, 12)
            };
            for (int i = 0; i < stock.Length; i++)
            {
                sizes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / stock.Length));
                stock[i] = Ui.TaoONhapSo(int.MaxValue);
                stock[i].Width = 65;
                stock[i].Dock = DockStyle.Fill;
                if (i == stock.Length - 1) stock[i].Margin = new Padding(0, 3, 0, 6);
                sizes.Controls.Add(Ui.TaoNhan(Shop.Sizes[i]), i, 0);
                sizes.Controls.Add(stock[i], i, 1);
            }
            Ui.ThemHang(layout, sizes);
            var save = Ui.TaoNut("Lưu mẫu", (s, e) => Ui.ThucHienAnToan(LuuMauAo));
            var cancel = Ui.TaoNut("Đóng", (s, e) => Close());
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(save, cancel));
            Controls.Add(layout);
            AcceptButton = save;
            CancelButton = cancel;
        }
    }
}
