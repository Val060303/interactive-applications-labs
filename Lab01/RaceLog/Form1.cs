public class Form1 : Screen
{
    const int MinTime = 30, MaxTime = 600;
    readonly TextBox txtDriver = new() { Width = 180 };
    readonly TextBox txtTime = new() { Width = 80 };
    readonly ComboBox cmbCar = Choice("Street","Sport","Prototype");
    readonly ComboBox cmbTrack = Choice("Учебный овал","Городское кольцо","Спринт");
    readonly ListBox lstResults = new() { IntegralHeight = false, HorizontalScrollbar = true };

    public Form1()
    {
        Header("01   Журнал заездов");
        Row(Caption("Пилот"),txtDriver,Caption("Время, с"),txtTime,Caption("от 30 до 600"));
        Row(Caption("Автомобиль"),cmbCar,Caption("Трасса"),cmbTrack);
        Row(ActionButton("Добавить",btnAdd_Click),ActionButton("Удалить выбранную",btnDelete_Click),
            ActionButton("Очистить поля",btnClear_Click));
        FillArea(lstResults);
        Row(status);
        ClearInput();
    }
    void ShowError(string message, Control field)
    {
        status.Text = $"{message}   Результатов: {lstResults.Items.Count}";
        field.Focus();
    }
    void ClearInput()
    {
        txtDriver.Clear();
        txtTime.Clear();
        cmbCar.SelectedIndex = cmbTrack.SelectedIndex = 0;
        status.Text = $"Результатов: {lstResults.Items.Count}";
        txtDriver.Focus();
    }
    void btnAdd_Click(object? sender, EventArgs e)
    {
        string driver = txtDriver.Text.Trim();
        if (driver == "") { ShowError("Введите имя пилота.",txtDriver); return; }
        if (cmbCar.SelectedIndex < 0) { ShowError("Выберите автомобиль.",cmbCar); return; }
        if (cmbTrack.SelectedIndex < 0) { ShowError("Выберите трассу.",cmbTrack); return; }
        if (!int.TryParse(txtTime.Text,out int seconds)) { ShowError("Введите целое число секунд.",txtTime); return; }
        if (seconds < MinTime || seconds > MaxTime) { ShowError("Допустимо от 30 до 600 секунд.",txtTime); return; }
        lstResults.Items.Add($"{driver} | {cmbCar.Text} | {cmbTrack.Text} | {seconds} с");
        ClearInput();
    }
    void btnDelete_Click(object? sender, EventArgs e)
    {
        if (lstResults.SelectedIndex < 0) { ShowError("Выберите результат.",lstResults); return; }
        lstResults.Items.RemoveAt(lstResults.SelectedIndex);
        status.Text = $"Результатов: {lstResults.Items.Count}";
    }
    void btnClear_Click(object? sender, EventArgs e) => ClearInput();
}
