public class Screen : Form
{
    protected readonly Label status = new() { AutoSize = true, MaximumSize = new Size(840,0) };
    readonly TableLayoutPanel panel = new() { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
    protected Screen()
    {
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(244,247,251);
        ForeColor = Color.FromArgb(23,43,69);
        ClientSize = new Size(960,620);
        MinimumSize = new Size(920,560);
        StartPosition = FormStartPosition.CenterScreen;
        Padding = new Padding(20);
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        Controls.Add(panel);
    }
    protected void Header(string title)
    {
        Text = title;
        Row(new Label { Text = title, Font = new Font(Font.FontFamily,17,FontStyle.Bold), AutoSize = true });
    }
    protected static Label Caption(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(4,7,5,4) };
    protected static Button ActionButton(string text, EventHandler click)
    {
        var b = new Button { AutoSize = true, Text = text, FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(25,82,145), ForeColor = Color.White, Padding = new Padding(7,2,7,2) };
        b.FlatAppearance.BorderSize = 0;
        b.Click += click;
        return b;
    }
    protected void Row(params Control[] controls)
    {
        var line = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0,3,0,3) };
        line.Controls.AddRange(controls);
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(line,0,panel.RowCount++);
    }
    protected void FillArea(Control control)
    {
        control.Dock = DockStyle.Fill;
        panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        panel.Controls.Add(control,0,panel.RowCount++);
    }
    protected static ComboBox Choice(params string[] values)
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 185 };
        box.Items.AddRange(values);
        box.SelectedIndex = 0;
        return box;
    }
    protected readonly DataGridView grid = new() { ReadOnly = true, MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoGenerateColumns = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
        BackgroundColor = Color.White, BorderStyle = BorderStyle.None, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    protected void Table()
    {
        foreach (var (key,title) in new[] { ("Id","№"), ("Driver","Пилот"), ("Car","Автомобиль"), ("Track","Трасса"), ("LapSeconds","Время, с") })
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, DataPropertyName = key,
                FillWeight = key == "Id" ? 35 : 110, SortMode = DataGridViewColumnSortMode.NotSortable });
        grid.RowTemplate.Height = 30;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.AliceBlue;
        FillArea(grid);
    }
}
