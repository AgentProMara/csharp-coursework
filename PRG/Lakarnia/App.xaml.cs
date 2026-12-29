using Lakarnia.Models;
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Lakarnia
{
    public partial class App : Application
    {
        private SplashScreen _splash;
        private MainWindow _mainWindow;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Обработка необработанных исключений
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            // Глобальная обработка горячих клавиш для всех окон
            EventManager.RegisterClassHandler(typeof(Window), Window.KeyDownEvent, new KeyEventHandler(GlobalKeyDownHandler));
            EventManager.RegisterClassHandler(typeof(Window), Window.PreviewKeyDownEvent, new KeyEventHandler(GlobalPreviewKeyDownHandler));

            // Показываем заставку (она сама создаст MainWindow)
            _splash = new SplashScreen();
            _splash.Show();
        }

        // Обработка Tab, Enter, Escape (Preview для захвата до других обработчиков)
        private void GlobalPreviewKeyDownHandler(object sender, KeyEventArgs e)
        {
            var activeWindow = Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            if (activeWindow == null) return;

            // ============ ESCAPE - закрыть текущее диалоговое окно или выйти ============
            if (e.Key == Key.Escape)
            {
                // Если активное окно - диалог (не главные окна), закрываем его
                if (activeWindow is DiagnosisDialog ||
                    activeWindow is TreatmentDialog ||
                    activeWindow is DoctorAppointmentDialog ||
                    activeWindow is EditAppointmentDialog ||
                    activeWindow is AppointmentDialog ||
                    activeWindow is DoctorScheduleDialog ||
                    activeWindow is DoctorScheduleViewDialog ||
                    activeWindow is UserSettingsDialog ||
                    activeWindow is DoctorSettingsDialog ||
                    activeWindow is UserDialog ||
                    activeWindow is DoctorsManagementDialog)
                {
                    activeWindow.Close();
                    e.Handled = true;
                    return;
                }

                // Для главных окон - запрос на выход
                if (activeWindow is AdminWindow ||
                    activeWindow is DoctorWindow ||
                    activeWindow is PatientWindow ||
                    activeWindow is MainWindow)
                {
                    var result = MessageBox.Show("Выйти из аккаунта?", "Подтверждение",
                        MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result == MessageBoxResult.Yes)
                    {
                        ShowMainWindow();
                        activeWindow.Close();
                    }
                    e.Handled = true;
                    return;
                }

                // Для окна регистрации
                if (activeWindow is RegisterWindow)
                {
                    activeWindow.Close();
                    e.Handled = true;
                    return;
                }
            }

            // ============ ENTER - подтверждение действия ============
            if (e.Key == Key.Enter)
            {
                // Для диалогов - сохранить
                if (activeWindow is DiagnosisDialog dialog)
                {
                    var saveButton = dialog.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                if (activeWindow is TreatmentDialog treatmentDialog)
                {
                    var saveButton = treatmentDialog.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                if (activeWindow is DoctorAppointmentDialog docAppDialog)
                {
                    var saveButton = docAppDialog.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                if (activeWindow is EditAppointmentDialog editDialog)
                {
                    var saveButton = editDialog.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                if (activeWindow is AppointmentDialog appDialog)
                {
                    var saveButton = appDialog.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                if (activeWindow is UserSettingsDialog userSettings)
                {
                    var saveButton = userSettings.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                if (activeWindow is DoctorSettingsDialog doctorSettings)
                {
                    var saveButton = doctorSettings.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                if (activeWindow is UserDialog userDialog)
                {
                    var saveButton = userDialog.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                if (activeWindow is DoctorsManagementDialog doctorsDialog)
                {
                    var saveButton = doctorsDialog.FindName("saveButton") as System.Windows.Controls.Button;
                    if (saveButton != null && saveButton.IsEnabled)
                    {
                        saveButton.Command?.Execute(null);
                        saveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                // Для MainWindow (окно входа) - клик по кнопке "Войти"
                if (activeWindow is MainWindow mainWindow)
                {
                    var loginButton = mainWindow.FindName("loginButton") as System.Windows.Controls.Button;
                    if (loginButton != null && loginButton.IsEnabled)
                    {
                        loginButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }

                // Для RegisterWindow - клик по кнопке "Зарегистрироваться"
                if (activeWindow is RegisterWindow registerWindow)
                {
                    var registerButton = registerWindow.FindName("registerButton") as System.Windows.Controls.Button;
                    if (registerButton != null && registerButton.IsEnabled)
                    {
                        registerButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                    e.Handled = true;
                    return;
                }
            }
        }

        private void GlobalKeyDownHandler(object sender, KeyEventArgs e)
        {
            var activeWindow = Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            if (activeWindow == null) return;

            // ============ ГЛОБАЛЬНЫЕ ГОРЯЧИЕ КЛАВИШИ (для всех окон) ============

            // Ctrl+Q - выход из аккаунта
            if (e.Key == Key.Q && Keyboard.Modifiers == ModifierKeys.Control)
            {
                var result = MessageBox.Show("Выйти из аккаунта?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    ShowMainWindow();
                    activeWindow.Close();
                }
                e.Handled = true;
                return;
            }

            // Alt+F4 - выход из программы
            if (e.Key == Key.F4 && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                var result = MessageBox.Show("Завершить работу программы?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    Shutdown();
                }
                e.Handled = true;
                return;
            }

            // Ctrl+H - помощь (для всех окон)
            if (e.Key == Key.H && Keyboard.Modifiers == ModifierKeys.Control)
            {
                ShowHelp(activeWindow);
                e.Handled = true;
                return;
            }

            // F1 - о программе
            if (e.Key == Key.F1)
            {
                ShowAbout(activeWindow);
                e.Handled = true;
                return;
            }

            // ============ ADMIN WINDOW ============
            if (activeWindow is AdminWindow adminWindow)
            {
                // F5 - обновить данные
                if (e.Key == Key.F5)
                {
                    var method = adminWindow.GetType().GetMethod("RefreshData",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    if (method != null)
                        method.Invoke(adminWindow, null);
                    else
                    {
                        var loadMethod = adminWindow.GetType().GetMethod("LoadAllData",
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        loadMethod?.Invoke(adminWindow, null);
                    }
                    e.Handled = true;
                }
                // Ctrl+E - экспорт в Excel
                else if (e.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var method = adminWindow.GetType().GetMethod("ExportExcel_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(adminWindow, new object[] { null, null });
                    e.Handled = true;
                }
                // Ctrl+P - экспорт в PDF
                else if (e.Key == Key.P && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var method = adminWindow.GetType().GetMethod("ExportPdf_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(adminWindow, new object[] { null, null });
                    e.Handled = true;
                }
                // Ctrl+Shift+P - печать
                else if (e.Key == Key.P && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
                {
                    var method = adminWindow.GetType().GetMethod("Print_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(adminWindow, new object[] { null, null });
                    e.Handled = true;
                }
            }

            // ============ DOCTOR WINDOW ============
            if (activeWindow is DoctorWindow doctorWindow)
            {
                // F5 - обновить данные
                if (e.Key == Key.F5)
                {
                    var method = doctorWindow.GetType().GetMethod("Refresh_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(doctorWindow, new object[] { null, null });
                    e.Handled = true;
                }
                // Ctrl+N - новая запись
                else if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var method = doctorWindow.GetType().GetMethod("NewAppointment_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(doctorWindow, new object[] { null, null });
                    e.Handled = true;
                }
                // Ctrl+E - экспорт записей
                else if (e.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var method = doctorWindow.GetType().GetMethod("ExportAppointments_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(doctorWindow, new object[] { null, null });
                    e.Handled = true;
                }
                // Ctrl+S - настройки
                else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var method = doctorWindow.GetType().GetMethod("Settings_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(doctorWindow, new object[] { null, null });
                    e.Handled = true;
                }
            }

            // ============ PATIENT WINDOW ============
            if (activeWindow is PatientWindow patientWindow)
            {
                // F5 - обновить данные
                if (e.Key == Key.F5)
                {
                    var method = patientWindow.GetType().GetMethod("Refresh_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(patientWindow, new object[] { null, null });
                    e.Handled = true;
                }
                // Ctrl+N - новая запись
                else if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var method = patientWindow.GetType().GetMethod("NewAppointment_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(patientWindow, new object[] { null, null });
                    e.Handled = true;
                }
                // Ctrl+E - экспорт записей
                else if (e.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var method = patientWindow.GetType().GetMethod("ExportMyAppointments_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(patientWindow, new object[] { null, null });
                    e.Handled = true;
                }
                // Ctrl+S - настройки профиля
                else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var method = patientWindow.GetType().GetMethod("Settings_Click",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(patientWindow, new object[] { null, null });
                    e.Handled = true;
                }
            }
        }

        private void ShowHelp(Window window)
        {
            string helpText =
                "🏥 ЛЯКАРНЯ - Справка\n\n" +
                "=== Горячие клавиши ===\n" +
                "F1 - О программе\n" +
                "F5 - Обновить данные\n" +
                "Ctrl+H - Помощь\n" +
                "Ctrl+Q - Выйти из аккаунта\n" +
                "Alt+F4 - Выход из программы\n" +
                "Enter - Подтвердить действие (Сохранить/Войти)\n" +
                "Esc - Закрыть окно/Выйти из аккаунта\n" +
                "Tab - Переключение между полями\n\n" +
                "=== Администратор ===\n" +
                "Ctrl+E - Экспорт в Excel\n" +
                "Ctrl+P - Экспорт в PDF\n" +
                "Ctrl+Shift+P - Печать\n\n" +
                "=== Врач ===\n" +
                "Ctrl+N - Новая запись\n" +
                "Ctrl+E - Экспорт записей\n" +
                "Ctrl+S - Настройки\n\n" +
                "=== Пациент ===\n" +
                "Ctrl+N - Новая запись\n" +
                "Ctrl+E - Экспорт записей\n" +
                "Ctrl+S - Настройки профиля";

            MessageBox.Show(helpText, "Помощь", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ShowAbout(Window window)
        {
            MessageBox.Show(
                "🏥 ЛЯКАРНЯ\nВерсия 1.0\n\n" +
                "Учреждение здравоохранения\n" +
                "Современная медицина, забота о каждом\n\n" +
                "© 2026 Все права защищены",
                "О программе", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show($"Ошибка Лякарни: {e.Exception.Message}", "Ошибка",
                           MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                MessageBox.Show($"Критическая ошибка в системе Лякарня: {ex.Message}",
                               "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                var currentProcessId = Process.GetCurrentProcess().Id;
                var processes = Process.GetProcessesByName("Lakarnia");

                foreach (var process in processes)
                {
                    if (process.Id != currentProcessId)
                    {
                        try
                        {
                            process.Kill();
                            process.WaitForExit(1000);
                        }
                        catch { }
                    }
                }
            }
            catch { }

            base.OnExit(e);
        }

        public static void ForceExit()
        {
            try
            {
                Environment.Exit(0);
            }
            catch { }
        }

        // Метод для показа главного окна (при выходе из аккаунта)
        public void ShowMainWindow()
        {
            Dispatcher.Invoke(() =>
            {
                if (_mainWindow == null)
                {
                    _mainWindow = new MainWindow();
                }

                // Очищаем поля и показываем окно
                _mainWindow.ShowAndClear();
            });
        }

        // Метод для закрытия главного окна
        public void CloseMainWindow()
        {
            Dispatcher.Invoke(() =>
            {
                if (_mainWindow != null)
                {
                    _mainWindow.Close();
                    _mainWindow = null;
                }
            });
        }
    }
}