using System.Windows;
using ExpoPlanner.Models;

namespace ExpoPlanner.Views
{
    public partial class ParticipantDialogWindow : Window
    {
        private Participant _editingParticipant;

        public string ParticipantName => txtName.Text;
        public string ContactPerson => txtContactPerson.Text;
        public string Phone => txtPhone.Text;
        public string Email => txtEmail.Text;
        public string Notes => txtNotes.Text;

        public ParticipantDialogWindow()
        {
            InitializeComponent();
            _editingParticipant = null;
            Title = "Новый участник";
        }

        public ParticipantDialogWindow(Participant participant)
        {
            InitializeComponent();
            _editingParticipant = participant;
            Title = "Редактирование участника";

            txtName.Text = participant.Name;
            txtContactPerson.Text = participant.ContactPerson;
            txtPhone.Text = participant.Phone;
            txtEmail.Text = participant.Email;
            txtNotes.Text = participant.Notes;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название организации", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_editingParticipant != null)
            {
                _editingParticipant.Name = txtName.Text;
                _editingParticipant.ContactPerson = txtContactPerson.Text;
                _editingParticipant.Phone = txtPhone.Text;
                _editingParticipant.Email = txtEmail.Text;
                _editingParticipant.Notes = txtNotes.Text;
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}