using System.Windows;
using MebelCeh.Common;
using MebelCeh.Data;

namespace MebelCeh.Dialogs;

public partial class ClientEditWindow : Window
{
    private readonly int? _id;

    public ClientEditWindow(int? clientId)
    {
        InitializeComponent();
        _id = clientId;

        Title = clientId is null ? "Новый клиент" : "Редактирование клиента";

        if (clientId is not null)
        {
            using var db = new AppDbContext();
            var client = db.Clients.Find(clientId.Value);
            if (client is not null)
            {
                NameBox.Text = client.Name;
                PhoneBox.Text = client.Phone;
                EmailBox.Text = client.Email;
                AddressBox.Text = client.Address;
            }
        }

        Loaded += (_, _) => NameBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var phone = PhoneBox.Text.Trim();

        if (name.Length == 0 || phone.Length == 0)
        {
            Ui.Error("Заполните имя и телефон.");
            return;
        }

        try
        {
            using var db = new AppDbContext();

            if (_id is null)
            {
                db.Clients.Add(new Models.Client
                {
                    Name = name,
                    Phone = phone,
                    Email = NullIfEmpty(EmailBox.Text),
                    Address = NullIfEmpty(AddressBox.Text)
                });
            }
            else
            {
                var client = db.Clients.Find(_id.Value);
                if (client is null)
                {
                    Ui.Error("Клиент не найден.");
                    return;
                }

                client.Name = name;
                client.Phone = phone;
                client.Email = NullIfEmpty(EmailBox.Text);
                client.Address = NullIfEmpty(AddressBox.Text);
            }

            db.SaveChanges();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private static string? NullIfEmpty(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
