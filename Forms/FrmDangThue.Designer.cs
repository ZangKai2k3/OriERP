using System.Drawing;
using System.Windows.Forms;

namespace OriERP.Forms
{
    internal sealed partial class FrmDangThue
    {
        private DataGridView grid;
        private ComboBox status;
        private Button exportPdf, settle, reschedule, cancel, handover, returnHistory;
        private Label balance;

        private void KhoiTaoGiaoDien()
        {
            var layout = Ui.TaoBoCucDoc();
            layout.BackColor = Ui.Blush;
            Ui.ThemHang(layout, Ui.TaoTieuDe("Áo đang thuê"));
            status = Ui.TaoDanhSachChon(210);
            status.Items.AddRange(new object[] { "Đang thuê", "Đã thanh toán và trả áo", "Đã hủy", "Đã đặt trước" });
            status.SelectedIndex = 0;
            status.SelectedIndexChanged += (s, e) => TaiLaiSauThaoTac();
            exportPdf = Ui.TaoNut("In hợp đồng (PDF)", (s, e) => Ui.ThucHienAnToan(XuatPdfHopDong));
            settle = Ui.TaoNut("Thanh toán và trả áo", (s, e) => Ui.ThucHienAnToan(ThanhToanVaTraAo));
            settle.UseMnemonic = false;
            reschedule = Ui.TaoNut("Đổi hạn trả", (s, e) => Ui.ThucHienAnToan(DoiHanTra));
            cancel = Ui.TaoNut("Hủy phiếu", (s, e) => Ui.ThucHienAnToan(HuyPhieuThue));
            handover = Ui.TaoNut("Xác nhận giao áo", (s, e) => Ui.ThucHienAnToan(GiaoAoDaDat));
            returnHistory = Ui.TaoNut("Lịch sử trả", (s, e) => Ui.ThucHienAnToan(XemLichSuTra));
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(status, Ui.TaoNut("Làm mới", (s, e) => TaiLaiSauThaoTac()),
                settle, handover, exportPdf, reschedule, cancel, returnHistory));
            grid = Ui.TaoLuoi();
            grid.AutoGenerateColumns = false;
            foreach (var column in new[] { "MaPhieu", "HoTen", "NgayThue", "NgayTraDuKien", "NgayTraThucTe",
                "TienCoc", "TongTienThue", "PhiPhat", "SoTienConLai" })
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = column, DataPropertyName = column, MinimumWidth = 72 });
            foreach (var column in new[] { "NgayThue", "NgayTraDuKien", "NgayTraThucTe" })
            {
                grid.Columns[column].MinimumWidth = 118;
                grid.Columns[column].FillWeight = 130;
            }
            grid.Columns["SoTienConLai"].MinimumWidth = 190;
            grid.Columns["SoTienConLai"].FillWeight = 210;
            DatTieuDeDanhSach();
            grid.CurrentCellChanged += (s, e) => CapNhatSauKhiChonPhieu();
            grid.CellFormatting += HienThiSoDu;
            Ui.ThemHang(layout, grid, true);
            balance = Ui.TaoNhan("");
            balance.ForeColor = Ui.Accent;
            balance.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            Ui.ThemHang(layout, balance);
            Controls.Add(layout);
        }
    }
}
