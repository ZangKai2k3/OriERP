using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using OriERP.Services;

namespace OriERP.Forms
{
    internal static class Ui
    {
        internal static readonly Color Ink = Color.FromArgb(52, 48, 52);
        internal static readonly Color Accent = Color.FromArgb(69, 64, 69);
        internal static readonly Color Paper = Color.FromArgb(249, 248, 247);
        internal static readonly Color Blush = Color.FromArgb(255, 240, 245);
        internal static readonly Color ButtonBorder = Color.FromArgb(99, 90, 97);
        internal static readonly Color Muted = Color.FromArgb(90, 90, 90);
        internal static readonly Color Line = Color.FromArgb(223, 216, 218);

        public static void ThemVienManh(Control control)
        {
            control.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics,
                control.ClientRectangle, Line, ButtonBorderStyle.Solid);
        }
        private sealed class NutNenDen : Button
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                if (Enabled)
                {
                    base.OnPaint(e);
                    return;
                }

                e.Graphics.Clear(Color.FromArgb(102, 97, 101));
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        public static Button TaoNut(string text, EventHandler click)
        {
            var button = new NutNenDen
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Text = text,
                MinimumSize = new Size(85, 36), FlatStyle = FlatStyle.Flat,
                Padding = new Padding(12, 1, 12, 1), Margin = new Padding(0, 0, 8, 6),
                BackColor = Accent, ForeColor = Color.White, Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderColor = ButtonBorder;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(86, 78, 85);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(58, 54, 58);
            button.Click += click;
            return button;
        }

        public static Label TaoNhan(string text)
        {
            return new Label { Text = text, AutoSize = true, ForeColor = Ink, Margin = new Padding(0, 7, 8, 6) };
        }

        public static Label TaoTieuDe(string text)
        {
            var label = TaoNhan(text);
            label.Font = new Font("Segoe UI", 21, FontStyle.Bold);
            return label;
        }

        public static TableLayoutPanel TaoBoCucDoc()
        {
            return new TableLayoutPanel
            {
                ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(22),
                BackColor = Paper, Margin = Padding.Empty
            };
        }

        public static void ThemHang(TableLayoutPanel stack, Control control, bool fill = false)
        {
            int row = stack.RowCount++;
            stack.RowStyles.Add(new RowStyle(fill ? SizeType.Percent : SizeType.AutoSize, fill ? 100 : 0));
            control.Dock = fill ? DockStyle.Fill : DockStyle.Top;
            stack.Controls.Add(control, 0, row);
        }

        public static FlowLayoutPanel TaoNhomDieuKhien(params Control[] controls)
        {
            var flow = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
            flow.Controls.AddRange(controls);
            return flow;
        }

        public static TableLayoutPanel TaoBangNhap()
        {
            var fields = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return fields;
        }

        public static FlowLayoutPanel XepDoc(params Control[] controls)
        {
            var stack = TaoNhomDieuKhien(controls);
            stack.FlowDirection = FlowDirection.TopDown;
            stack.WrapContents = false;
            return stack;
        }

        public static void ThemTruongNhap(TableLayoutPanel fields, string title, Control control)
        {
            int row = fields.RowCount++;
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(TaoNhan(title), 0, row);
            fields.Controls.Add(control, 1, row);
        }

        public static DataGridView TaoLuoi()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
                ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowTemplate = { Height = 33 },
                EnableHeadersVisualStyles = false, GridColor = Line,
                CellBorderStyle = DataGridViewCellBorderStyle.Single,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Paper;
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Paper;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(7, 5, 7, 5);
            grid.DefaultCellStyle.ForeColor = Ink;
            grid.DefaultCellStyle.Padding = new Padding(7, 0, 7, 0);
            grid.RowsDefaultCellStyle.BackColor = Color.FromArgb(235, 247, 235);
            grid.RowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(180, 216, 187);
            grid.DefaultCellStyle.SelectionForeColor = Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 218);
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 225, 164);
            return grid;
        }

        public static DataRow LayDongDangChon(DataGridView grid)
        {
            var view = grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as DataRowView;
            return view == null ? null : view.Row;
        }

        public static void ThemCotAnhAo(DataGridView grid, FileStorageService files,
            Func<object, string> layDuongDan)
        {
            var blank = new Bitmap(1, 1);
            var cache = new Dictionary<string, Bitmap>();
            var photo = new DataGridViewImageColumn
            {
                Name = "Photo", HeaderText = "Ảnh áo", MinimumWidth = 150, FillWeight = 145,
                ImageLayout = DataGridViewImageCellLayout.Zoom,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DefaultCellStyle = { NullValue = blank }
            };
            grid.RowTemplate.Height = 108;
            grid.Columns.Insert(0, photo);
            grid.CellFormatting += (s, e) =>
            {
                if (e.ColumnIndex != photo.Index || e.RowIndex < 0) return;
                string path = layDuongDan(grid.Rows[e.RowIndex].DataBoundItem);
                Bitmap image = null;
                if (!String.IsNullOrWhiteSpace(path) && !cache.TryGetValue(path, out image))
                {
                    try { image = FileStorageService.TaoAnhXemTruoc(files.LayDuongDanAnh(path), 280, 155); }
                    catch (ArgumentException) { }
                    catch (InvalidDataException) { }
                    catch (IOException) { }
                    catch (InvalidOperationException) { }
                    catch (UnauthorizedAccessException) { }
                    cache[path] = image;
                }
                e.Value = image ?? blank;
                e.FormattingApplied = true;
            };
            Action clear = () =>
            {
                foreach (var image in cache.Values) if (image != null) image.Dispose();
                cache.Clear();
            };
            grid.DataSourceChanged += (s, e) => clear();
            grid.Disposed += (s, e) => { clear(); blank.Dispose(); };
        }

        public static void DatTieuDeCot(DataGridView grid, string name, string label, string format = null)
        {
            var column = grid.Columns[name];
            if (column == null) return;
            column.HeaderText = label;
            if (format != null) column.DefaultCellStyle.Format = format;
        }

        public static void AnCot(DataGridView grid, params string[] names)
        {
            foreach (var name in names)
                if (grid.Columns.Contains(name)) grid.Columns[name].Visible = false;
        }

        private sealed class ONhapTien : NumericUpDown
        {
            protected override void OnLeave(EventArgs e)
            {
                ValidateEditText();
                base.OnLeave(e);
            }

            protected override void ValidateEditText()
            {
                var value = DocSoDangNhap(this);
                UserEdit = false;
                if (!value.HasValue) return;
                Value = value.Value;
                UpdateEditText();
            }
        }

        public static NumericUpDown TaoONhapSo(decimal max, int width = 142, int decimals = 0, bool tien = false)
        {
            var input = tien ? new ONhapTien() : new NumericUpDown();
            input.Maximum = max;
            input.Width = width;
            input.ThousandsSeparator = true;
            input.DecimalPlaces = decimals;
            input.TextAlign = HorizontalAlignment.Right;
            input.Margin = new Padding(0, 3, 8, 6);
            return input;
        }

        public static decimal? DocSoDangNhap(NumericUpDown input)
        {
            var text = input.Text.Trim();
            if (text.Length == 0) return 0;
            decimal value;
            if (!Decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value) ||
                value < input.Minimum || value > input.Maximum || value != Decimal.Round(value, input.DecimalPlaces))
                return null;
            return value;
        }

        public static DateTimePicker TaoOChonNgay(bool time)
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom, Width = time ? 175 : 128,
                CustomFormat = time ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy",
                Margin = new Padding(0, 3, 8, 6)
            };
        }

        public static ComboBox TaoDanhSachChon(int width)
        {
            return new ComboBox { Width = width, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 3, 8, 6) };
        }

        public static TextBox TaoONhapChu(int width, int limit)
        {
            return new TextBox { Width = width, MaxLength = limit, Margin = new Padding(0, 3, 8, 6) };
        }

        public static PictureBox TaoKhungAnh(int width, int height)
        {
            return new PictureBox { Width = width, Height = height, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };
        }

        public static void ThayAnh(PictureBox box, Image image)
        {
            var old = box.Image;
            box.Image = image;
            if (old != null) old.Dispose();
        }

        public static string ChonTepAnh(IWin32Window owner)
        {
            using (var dialog = new OpenFileDialog { Title = "Chọn tệp ảnh", Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp" })
                return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
        }

        public static void ThietLapHopThoai(Form form, string title, int width, int height)
        {
            form.Text = title;
            form.ClientSize = new Size(width, height);
            form.StartPosition = FormStartPosition.CenterParent;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MinimizeBox = false;
            form.MaximizeBox = false;
            form.ShowInTaskbar = false;
            form.Font = new Font("Segoe UI", 10);
            form.BackColor = Paper;
            form.ForeColor = Ink;
        }

        public static void ThucHienAnToan(Action action)
        {
            try { action(); }
            catch (Exception error) { BaoLoi(error); }
        }

        public static void BaoLoi(Exception error)
        {
            while (error is TargetInvocationException && error.InnerException != null)
                error = error.InnerException;
            var sql = error as SqlException;
            string message = error.Message;
            if (sql != null && (sql.Number < 51000 || sql.Number >= 52000))
                message = sql.Number == -2 ? "Máy chủ SQL phản hồi quá chậm."
                    : "Không thể thực hiện thao tác với SQL Server. Mã lỗi: " + sql.Number;
            HienThongBao("Không thể hoàn tất thao tác", message);
        }

        public static void ThongBao(string message)
        {
            HienThongBao("Thông báo Ori ERP", message, compact: true);
        }

        public static bool HoiXacNhan(string text)
        {
            return HienThongBao("Xác nhận thao tác", text, true) == DialogResult.Yes;
        }

        public static bool HoiTiepTuc(string text)
        {
            return HienThongBao("Phiếu thuê chưa lưu", text, xacNhan: true, tiepTuc: true) != DialogResult.No;
        }

        private static DialogResult HienThongBao(string tieuDe, string noiDung, bool xacNhan = false, bool compact = false, bool tiepTuc = false)
        {
            using (var hopThoai = new Form())
            {
                ThietLapHopThoai(hopThoai, tieuDe, compact ? 350 : 490, 185);
                var chieuCaoChu = TextRenderer.MeasureText(noiDung, hopThoai.Font,
                    new Size(hopThoai.ClientSize.Width - 44, 0), TextFormatFlags.WordBreak).Height;
                if (compact) hopThoai.ClientSize = new Size(hopThoai.ClientSize.Width,
                    Math.Max(112, Math.Min(200, chieuCaoChu + 82)));
                hopThoai.StartPosition = Form.ActiveForm == null
                    ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
                var boCuc = TaoBoCucDoc();
                ThemHang(boCuc, new TextBox
                {
                    Text = noiDung, Multiline = true, ReadOnly = true, TabStop = false,
                    BorderStyle = BorderStyle.None, BackColor = Paper,
                    ScrollBars = compact && chieuCaoChu <= 110 ? ScrollBars.None : ScrollBars.Vertical
                }, true);
                var nutDong = TaoNut(xacNhan ? "Không" : "Đóng",
                    (s, e) => hopThoai.DialogResult = xacNhan ? DialogResult.No : DialogResult.OK);
                if (!xacNhan) nutDong.Margin = Padding.Empty;
                var nut = TaoNhomDieuKhien();
                Button nutDongY = null;
                if (xacNhan)
                    nutDongY = TaoNut(tiepTuc ? "Có" : "Xác nhận", (s, e) => hopThoai.DialogResult = DialogResult.Yes);
                if (tiepTuc) nut.Controls.AddRange(new Control[] { nutDongY, nutDong });
                else
                {
                    nut.Controls.Add(nutDong);
                    if (xacNhan) nut.Controls.Add(nutDongY);
                }
                ThemHang(boCuc, nut);
                nut.Dock = DockStyle.None;
                nut.Anchor = AnchorStyles.None;
                hopThoai.Controls.Add(boCuc);
                if (!tiepTuc) hopThoai.CancelButton = nutDong;
                hopThoai.AcceptButton = tiepTuc ? nutDongY : nutDong;
                return hopThoai.ShowDialog(Form.ActiveForm);
            }
        }
    }
}
