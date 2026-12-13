namespace GUI;
class FrmMain : Screen
{
    public bool Logout;
    readonly GymService service;
    readonly Panel body;
    readonly Button[] buttons = new Button[6];
    readonly string[] titles = ["Tổng quan", "Hội viên", "Gói tập", "Đăng ký & gia hạn", "Hóa đơn", "Thống kê"];
    public FrmMain(GymService service)
    {
        this.service = service;
        ClientSize = new(1100, 620);
        var side = this.Put(new Panel { BackColor = Color.FromArgb(11, 14, 15) }, 0, 0, 200, 620);
        side.Txt("GYM  /  MGR", 20, 26, 175, 17, Lime, 46);
        side.Txt("QUẢN LÝ PHÒNG TẬP", 22, 70, 175, 9, Muted);
        body = this.Put(new Panel(), 200, 0, 900, 620);
        for (int i = 0; i < titles.Length; i++)
        {
            int index = i;
            buttons[i] = side.Btn(titles[i], 14, 132 + i * 52, 172, () => Open(index));
        }
        side.Txt("admin   /   Quản lý", 24, 501, 164, 10, Muted);
        side.Btn("Đăng xuất", 14, 546, 172, () => { Logout = true; Close(); return Task.CompletedTask; });
        Shown += (_, _) => buttons[0].PerformClick();
    }
    bool loading;
    async Task Open(int i)
    {
        if (loading) return;
        loading = true;
        try
        {
            var data = await service.Read();
            if (IsDisposed) return;
            Func<Task> reload = () => Open(i);
            Screen page = i switch
            {
                1 => new FrmHoiVien(service, data, reload),
                2 => new FrmGoiTap(service, data, reload),
                3 => new FrmDangKy(service, data, reload),
                4 => new FrmHoaDon(data),
                5 => new FrmThongKe(data),
                _ => new Dashboard(data)
            };
            page.TopLevel = false; page.FormBorderStyle = FormBorderStyle.None; page.Dock = DockStyle.Fill;
            page.Txt(titles[i], 30, 18, 490, 21, null, 52);
            page.Txt(DateTime.Today.ToString("dd / MM / yyyy"), 725, 30, 140, 11, Muted);
            if (body.Controls.Count > 0) body.Controls[0].Dispose();
            body.Controls.Add(page); page.Show();
            for (int j = 0; j < 6; j++)
            {
                buttons[j].BackColor = i == j ? Lime : Card;
                buttons[j].ForeColor = i == j ? Ink : Color.White;
            }
        }
        finally { loading = false; }
    }
}
class Dashboard : Screen
{
    public Dashboard(Snapshot d)
    {
        var today = DateTime.Today;
        var month = new DateTime(today.Year, today.Month, 1);
        string[] labels = ["Tổng hội viên", "Còn hạn", "Hết hạn", "Thu tháng này"];
        string[] values = [d.Members.Count.ToString(),
            d.Members.Count(h => d.Status(h.Id) == "Còn hạn").ToString(),
            d.Members.Count(h => d.Status(h.Id) == "Hết hạn").ToString(),
            Money(d.Revenue(month, month.AddMonths(1)))];
        for (int i = 0; i < 4; i++)
        {
            var box = this.Put(new Panel { BackColor = Card }, 32 + i * 210, 97, 200, 108);
            box.Txt(labels[i], 14, 10, 180, 10, Muted);
            box.Txt(values[i], 14, 43, 182, i == 3 ? 14 : 22, Lime, 48);
        }
        this.Txt("Doanh thu 6 tháng gần nhất", 32, 247, 530, 15);
        var sums = Enumerable.Range(-5, 6).Select(k => d.Revenue(month.AddMonths(k), month.AddMonths(k + 1))).ToArray();
        for (int i = 0; i < 6; i++)
        {
            int x = 32 + i * 139;
            int height = (int)(180.0 * sums[i] / Math.Max(1, sums.Max()));
            this.Txt(Money(sums[i]), x, 485 - height, 134, 10).TextAlign = ContentAlignment.MiddleCenter;
            this.Put(new Panel { BackColor = i == 5 ? Lime : Color.FromArgb(107, 156, 78) }, x + 27, 520 - height, 80, height);
            this.Txt(month.AddMonths(i - 5).ToString("MM/yyyy"), x, 530, 134, 10, Muted).TextAlign = ContentAlignment.MiddleCenter;
        }
    }
}
class FrmThongKe : Screen
{
    public FrmThongKe(Snapshot d)
    {
        this.Txt("Chọn ngày đối chiếu", 32, 88);
        var date = this.Date(212, 92, DateTime.Today);
        var totals = this.Txt("", 32, 145, 835, 12, Lime, 55);
        this.Txt("Gói bán chạy trong tháng đã chọn", 32, 225, 780, 14);
        var grid = this.Grid(279);
        void UpdateStats()
        {
            var day = date.Value.Date;
            var m = new DateTime(day.Year, day.Month, 1);
            var y = new DateTime(day.Year, 1, 1);
            totals.Text = $"Ngày   {Money(d.Revenue(day, day.AddDays(1)))}      /      Tháng   {Money(d.Revenue(m, m.AddMonths(1)))}      /      Năm   {Money(d.Revenue(y, y.AddYears(1)))}";
            grid.DataSource = d.Bills.Where(x => x.NgayThu >= m && x.NgayThu < m.AddMonths(1))
                .GroupBy(x => x.DangKy.GoiTapId).OrderByDescending(g => g.Count())
                .Select(g => new { Gói = g.First().DangKy.TenGoi, Lượt = g.Count(), Thu = Money(g.Sum(x => x.SoTien)) }).ToList();
        }
        date.MaxDate = DateTime.Today; date.ValueChanged += (_, _) => UpdateStats(); UpdateStats();
    }
}
class FrmHoaDon : Screen
{
    public FrmHoaDon(Snapshot d)
    {
        this.Txt("Tìm mã, tên, SĐT hoặc gói", 32, 95, 235, 10, Muted);
        var q = this.Input(260, 95, 420);
        var grid = this.Grid(150);
        void Filter()
        {
            grid.DataSource = d.Bills.Where(b => $"{b.Id} {b.DangKy.HoiVien.HoTen} {b.DangKy.HoiVien.SoDT} {b.DangKy.TenGoi}".Contains(q.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(b => new { Mã = b.Id, Ngày = b.NgayThu.ToString("dd/MM/yyyy"), Hội_viên = b.DangKy.HoiVien.HoTen, Gói = b.DangKy.TenGoi, Từ = b.DangKy.BatDau.ToString("dd/MM/yyyy"), Đến = b.DangKy.HetHan.AddDays(-1).ToString("dd/MM/yyyy"), Đã_thu = Money(b.SoTien) }).ToList();
            grid.Columns[0].FillWeight = 35; grid.Columns[2].FillWeight = 145;
            foreach (DataGridViewColumn c in grid.Columns) c.HeaderText = c.Name.Replace('_', ' ');
        }
        q.TextChanged += (_, _) => Filter(); Shown += (_, _) => Filter();
    }
}
