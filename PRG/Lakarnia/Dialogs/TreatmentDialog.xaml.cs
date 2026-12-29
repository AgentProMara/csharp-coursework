using System;
using System.Windows;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class TreatmentDialog : Window
    {
        private DataService _dataService;
        private Appointment _appointment;

        public TreatmentDialog(DataService dataService, Appointment appointment)
        {
            InitializeComponent();
            _dataService = dataService;
            _appointment = appointment;

            patientNameText.Text = appointment.Patient?.FullName ?? "Неизвестно";
            appointmentDateText.Text = $"{appointment.AppointmentDate:dd.MM.yyyy} в {appointment.StartTime}";

            // Загружаем существующее лечение из поля Treatment
            treatmentBox.Text = appointment.Treatment ?? "";

            treatmentBox.TextChanged += (s, e) => UpdateSaveButtonState();
            UpdateSaveButtonState();
        }

        private void UpdateSaveButtonState()
        {
            bool hasTreatment = !string.IsNullOrWhiteSpace(treatmentBox.Text);
            saveButton.IsEnabled = hasTreatment;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!saveButton.IsEnabled) return;

            try
            {
                string treatment = treatmentBox.Text.Trim();

                bool success = await _dataService.UpdateAppointmentTreatmentAsync(_appointment.Id, treatment);

                if (success)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Ошибка при сохранении лечения", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void TreatmentBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) { }
    }
}