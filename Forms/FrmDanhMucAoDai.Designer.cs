using System.Windows.Forms;

namespace OriERP.Forms
{
    internal sealed partial class FrmDanhMucAoDai
    {
        private DataGridView grid;
        private TextBox search;
        private Button add, edit, hide, toggle;
        private Label title, status;

        private void KhoiTaoGiaoDien()
        {
            var layout = Ui.TaoBoCucDoc();
            layout.BackColor = Ui.Blush;
            grid = Ui.TaoLuoi();
            grid.AutoGenerateColumns = false;
            Ui.ThemCotAnhAo(grid, files, item =>
            {
                var row = item as System.Data.DataRowView;
                return row == null ? null : row["HinhAnhPath"] as string;
            });
            foreach (var column in new[] { "MaAo", "GiaThue", "NgayNhap", "TongKho",
                "DangThue", "DangGiat", "KhaDung", "SoLanThue" })
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = column, DataPropertyName = column, MinimumWidth = 60 });
            Ui.DatTieuDeCot(grid, "MaAo", "Mã áo");
            grid.Columns["MaAo"].MinimumWidth = 96;
            grid.Columns["GiaThue"].MinimumWidth = 100;
            grid.Columns["NgayNhap"].MinimumWidth = 88;
            Ui.DatTieuDeCot(grid, "GiaThue", "Giá thuê 24h (VNĐ)", "N0");
            Ui.DatTieuDeCot(grid, "NgayNhap", "Ngày nhập", "dd/MM/yyyy");
            Ui.DatTieuDeCot(grid, "TongKho", "Tổng kho");
            Ui.DatTieuDeCot(grid, "DangThue", "Đang thuê");
            Ui.DatTieuDeCot(grid, "DangGiat", "Đang giặt");
            Ui.DatTieuDeCot(grid, "KhaDung", "Có thể thuê");
            Ui.DatTieuDeCot(grid, "SoLanThue", "Lượt thuê");
            grid.SelectionChanged += (s, e) => CapNhatNutThaoTac();
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Ui.ThucHienAnToan(SuaMauAo); };
            search = Ui.TaoONhapChu(260, 200);
            search.TextChanged += (s, e) => LocDanhMuc();
            add = Ui.TaoNut("Nhập áo dài", (s, e) => Ui.ThucHienAnToan(ThemMauAo));
            edit = Ui.TaoNut("Sửa mẫu", (s, e) => Ui.ThucHienAnToan(SuaMauAo));
            hide = Ui.TaoNut("Ẩn mẫu", (s, e) => Ui.ThucHienAnToan(DoiTrangThaiMauDaChon));
            toggle = Ui.TaoNut("Xem mẫu đã ẩn", (s, e) => Ui.ThucHienAnToan(() => TaiDanhMuc(!xemMauAn)));
            title = Ui.TaoTieuDe("Danh mục áo dài");
            status = Ui.TaoNhan("");
            Ui.ThemHang(layout, title);
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(add, edit, hide, toggle,
                Ui.TaoNut("Làm mới", (s, e) => Ui.ThucHienAnToan(LamMoiDanhMuc))));
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(Ui.TaoNhan("Tìm theo mã áo"), search, status));
            Ui.ThemHang(layout, grid, true);
            Controls.Add(layout);
        }
    }
}
