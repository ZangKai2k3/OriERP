using System.Windows.Forms;

namespace OriERP.Forms
{
    internal sealed partial class FrmDangGiat
    {
        private DataGridView grid;
        private NumericUpDown quantity;
        private Button done;

        private void KhoiTaoGiaoDien()
        {
            var layout = Ui.TaoBoCucDoc();
            layout.BackColor = Ui.Blush;
            Ui.ThemHang(layout, Ui.TaoTieuDe("Áo đang giặt"));
            quantity = Ui.TaoONhapSo(int.MaxValue);
            done = Ui.TaoNut("Đánh dấu giặt xong", (s, e) => Ui.ThucHienAnToan(XacNhanGiatXong));
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(Ui.TaoNut("Làm mới", (s, e) => Ui.ThucHienAnToan(LamMoiDanhSachGiat)),
                Ui.TaoNhan("Số áo giặt xong"), quantity, done));
            grid = Ui.TaoLuoi();
            grid.AutoGenerateColumns = false;
            foreach (var column in new[] { "MaAo", "SizeCode", "DangGiat" })
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = column, DataPropertyName = column });
            Ui.DatTieuDeCot(grid, "MaAo", "Mã áo");
            Ui.DatTieuDeCot(grid, "SizeCode", "Kích cỡ");
            Ui.DatTieuDeCot(grid, "DangGiat", "Đang giặt");
            grid.SelectionChanged += (s, e) => CapNhatSoAoDangGiat();
            Ui.ThemHang(layout, grid, true);
            Controls.Add(layout);
        }
    }
}
