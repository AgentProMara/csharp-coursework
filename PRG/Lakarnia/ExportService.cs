using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Lakarnia.Models;

namespace Lakarnia.Services
{
    public static class ExportService
    {
        public static async Task ExportToExcelAsync(List<Appointment> appointments, string filePath)
        {
            await Task.Run(() =>
            {
                var lines = new List<string>();
                lines.Add("ID;Пациент;Врач;Диагноз;Дата;Время;Статус");
                foreach (var a in appointments)
                {
                    string patientName = a.Patient?.FullName ?? "Неизвестно";
                    string doctorName = a.Doctor?.FullName ?? "Неизвестно";
                    string diagnosisName = a.Diagnosis?.Name ?? "Не установлен";

                    lines.Add($"{a.Id};{patientName};{doctorName};{diagnosisName};{a.AppointmentDate:dd.MM.yyyy};{a.StartTime};{(a.IsCompleted ? "Выполнено" : "Ожидает")}");
                }
                File.WriteAllLines(filePath.Replace(".xlsx", ".csv"), lines, System.Text.Encoding.UTF8);
            });
        }

        public static async Task ExportToPdfAsync(List<Appointment> appointments, string filePath)
        {
            await Task.Run(() =>
            {
                var content = $"ОТЧЕТ ПО ЗАПИСЯМ\nЛякарня\nДата: {DateTime.Now:dd.MM.yyyy HH:mm}\nВсего записей: {appointments.Count}\n\n";
                content += new string('=', 80) + "\n";
                foreach (var a in appointments)
                {
                    string patientName = a.Patient?.FullName ?? "Неизвестно";
                    string doctorName = a.Doctor?.FullName ?? "Неизвестно";
                    string diagnosisName = a.Diagnosis?.Name ?? "Не установлен";
                    string notes = a.Notes ?? "";

                    content += $"ID: {a.Id}\n";
                    content += $"Пациент: {patientName}\n";
                    content += $"Врач: {doctorName}\n";
                    content += $"Диагноз: {diagnosisName}\n";
                    content += $"Дата: {a.AppointmentDate:dd.MM.yyyy} {a.StartTime}\n";
                    if (!string.IsNullOrEmpty(notes))
                        content += $"Примечания: {notes}\n";
                    content += $"Статус: {(a.IsCompleted ? "Выполнено" : "Ожидает")}\n";
                    content += new string('-', 40) + "\n";
                }
                File.WriteAllText(filePath.Replace(".pdf", ".txt"), content, System.Text.Encoding.UTF8);
            });
        }
    }
}