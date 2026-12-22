using System;
using System.Drawing;
using System.Windows.Forms;

namespace OriERP.Forms
{
    internal sealed partial class FrmLichSuThayDoi
    {
        private DateTimePicker from, through;
        private ComboBox action, table;
        private DataGridView grid;
        private TextBox before, after;
        private Label result;
        private CheckBox allTime;
        private Button previous, next;

        private void KhoiTaoGiaoDien()
        {
            var layout = Ui.TaoBoCucDoc();
            layout.BackColor = Ui.Blush;
            Ui.ThemHang(layout, Ui.TaoTieuDe("Lịch sử thay đổi"));
            from = Ui.TaoOChonNgay(false);
            through = Ui.TaoOChonNgay(false);
            allTime = new CheckBox { Text = "Tất cả thời gian", Checked = true, AutoSize = true };
            from.Enabled = through.Enabled = false;
            allTime.CheckedChanged += (s, e) => from.Enabled = through.Enabled = !allTime.Checked;
            action = Ui.TaoDanhSachChon(124);
            action.DisplayMember = "Value";
            action.Items.AddRange(Array.ConvertAll(HanhDong, muc => (object)muc));
            action.SelectedIndex = 0;
            table = Ui.TaoDanhSachChon(142);
            table.DisplayMember = "Value";
            table.Items.AddRange(Array.ConvertAll(BangDuLieu, muc => (object)muc));
            table.SelectedIndex = 0;
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(Ui.TaoNhan("Từ"), from, Ui.TaoNhan("Đến"), through,
                Ui.TaoNhan("Hành động"), action, Ui.TaoNhan("Bảng"), table,
                Ui.TaoNut("Lọc", (s, e) => Ui.ThucHienAnToan(LamMoiLichSu))));
            result = Ui.TaoNhan("");
            previous = Ui.TaoNut("Trang trước", (s, e) => Ui.ThucHienAnToan(() => HienThiTrang(trang - 1)));
            next = Ui.TaoNut("Trang sau", (s, e) => Ui.ThucHienAnToan(() => HienThiTrang(trang + 1)));
            previous.Enabled = next.Enabled = false;
            Ui.ThemHang(layout, Ui.TaoNhomDieuKhien(allTime, previous, next, result));
            grid = Ui.TaoLuoi();
            grid.CellFormatting += HienThiTenTrongNhatKy;
            grid.SelectionChanged += (s, e) => HienThiChiTiet();
            Ui.ThemHang(layout, grid, true);
            before = TaoONoiDung();
            after = TaoONoiDung();
            var detail = new TableLayoutPanel { Height = 150, ColumnCount = 2, Margin = Padding.Empty };
            detail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            detail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            detail.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detail.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            detail.Controls.Add(Ui.TaoNhan("Giá trị cũ"), 0, 0);
            detail.Controls.Add(Ui.TaoNhan("Giá trị mới"), 1, 0);
            detail.Controls.Add(before, 0, 1);
            detail.Controls.Add(after, 1, 1);
            Ui.ThemHang(layout, detail);
            Controls.Add(layout);
        }

        private static TextBox TaoONoiDung()
        {
            return new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both,
                WordWrap = false, BackColor = Color.White, Font = new Font("Consolas", 10)
            };
        }
    }
}
