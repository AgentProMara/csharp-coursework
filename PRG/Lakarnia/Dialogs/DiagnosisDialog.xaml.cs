using System;
using System.Windows;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class DiagnosisDialog : Window
    {
        private DataService _dataService;
        private Appointment _appointment;

        public DiagnosisDialog(DataService dataService, Appointment appointment, System.Collections.Generic.List<Diagnosis> diagnoses)
        {
            InitializeComponent();
            _dataService = dataService;
            _appointment = appointment;

            patientNameText.Text = appointment.Patient?.FullName ?? "Неизвестно";
            appointmentDateText.Text = $"{appointment.AppointmentDate:dd.MM.yyyy} в {appointment.StartTime}";

            if (!string.IsNullOrWhiteSpace(appointment.DiagnosisText))
            {
                diagnosisBox.Text = appointment.DiagnosisText;
            }

            // Загружаем примечания врача (жалобы)
            notesBox.Text = appointment.Notes ?? "";

            diagnosisBox.TextChanged += (s, e) => UpdateSaveButtonState();

            UpdateSaveButtonState();
        }

        private void UpdateSaveButtonState()
        {
            bool hasDiagnosis = !string.IsNullOrWhiteSpace(diagnosisBox.Text);
            saveButton.IsEnabled = hasDiagnosis;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!saveButton.IsEnabled) return;

            try
            {
                string diagnosis = diagnosisBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(diagnosis))
                {
                    MessageBox.Show("Введите диагноз", "Ошибка");
                    return;
                }

                // Сохраняем диагноз и примечания (жалобы) врача
                bool success = await _dataService.UpdateAppointmentDiagnosisTextAsync(
                    _appointment.Id,
                    diagnosis,
                    notesBox.Text.Trim());

                if (success)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Ошибка при сохранении диагноза", "Ошибка");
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

        private void DiagnosisBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) { }
    }
}