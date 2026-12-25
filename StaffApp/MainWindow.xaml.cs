using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Sportmaster.Staff;

namespace StaffApp
{
    public partial class MainWindow : Window
    {
        /// <summary>Хранилище объектов класса Worker — стандартный список List.</summary>
        private readonly List<Worker> _workers = new List<Worker>();

        /// <summary>Работник, чья карточка открыта на изменение; null — добавляем нового.</summary>
        private Worker _editing;

        private readonly ObservableCollection<LogEntry> _log = new ObservableCollection<LogEntry>();
        private int _threshold = 5;

        private static readonly string[] CommonPositions =
        {
            "Продавец-консультант", "Кассир", "Кладовщик", "Администратор торгового зала"
        };

        public MainWindow()
        {
            InitializeComponent();

            LogList.ItemsSource = _log;
            Worker.Trace += OnWorkerTrace;

            foreach (string p in CommonPositions)
            {
                var chip = new Button { Content = p, Style = (Style)FindResource("Chip"), Focusable = false };
                chip.Click += (s, e) => { PositionBox.Text = p; PositionError.Text = ""; PositionBox.Style = FieldStyle; SalaryBox.Focus(); };
                PositionChips.Children.Add(chip);
            }

            AppendLog($"— {Worker.Organization}: учёт открыт. Здесь видно, какой конструктор создал объект и когда сработал деструктор.");
            RefreshAll();
            SetAddMode();
            Loaded += (s, e) => NameBox.Focus();
        }

        protected override void OnClosed(EventArgs e)
        {
            Worker.Trace -= OnWorkerTrace;
            base.OnClosed(e);
        }

        private Style FieldStyle => (Style)FindResource("Field");
        private Style FieldInvalidStyle => (Style)FindResource("FieldInvalid");

        // ============================ Вкладки и клавиши ============================

        private void Tab_Checked(object sender, RoutedEventArgs e)
        {
            if (StaffView == null || TrackView == null) return; // ещё идёт загрузка разметки

            bool track = TabTrack.IsChecked == true;
            StaffView.Visibility = track ? Visibility.Collapsed : Visibility.Visible;
            TrackView.Visibility = track ? Visibility.Visible : Visibility.Collapsed;

            if (track)
            {
                RunSearch(animate: true);
                Dispatcher.InvokeAsync(() => { YearsBox.Focus(); YearsBox.SelectAll(); });
            }
            else
            {
                Dispatcher.InvokeAsync(() => NameBox.Focus());
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (e.Key == Key.D1 || e.Key == Key.NumPad1) { TabStaff.IsChecked = true; e.Handled = true; }
                else if (e.Key == Key.D2 || e.Key == Key.NumPad2) { TabTrack.IsChecked = true; e.Handled = true; }
            }
        }

        // ============================ Карточка работника ============================

        private void FormField_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { SubmitForm(); e.Handled = true; }
            else if (e.Key == Key.Escape) { CancelEdit(); e.Handled = true; }
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e) => SubmitForm();

        private void CancelButton_Click(object sender, RoutedEventArgs e) => CancelEdit();

        /// <summary>Проверяет поля и либо создаёт нового работника, либо изменяет выбранного.</summary>
        private void SubmitForm()
        {
            ClearErrors();
            bool ok = true;

            ok &= Check(NameBox, NameError, () => Worker.ValidateFullName(NameBox.Text));
            ok &= Check(PositionBox, PositionError, () => Worker.ValidatePosition(PositionBox.Text));

            decimal salary = 0;
            if (!TryParseMoney(SalaryBox.Text, out salary))
                ok &= Fail(SalaryBox, SalaryError, SalaryBox.Text.Trim().Length == 0
                    ? "Укажите зарплату." : "Введите сумму числом, например 52 000.");
            else if (salary <= 0)
                ok &= Fail(SalaryBox, SalaryError, "Зарплата должна быть больше нуля.");
            else
                ok &= Check(SalaryBox, SalaryError, () => Worker.ValidateSalary(salary));

            int year = 0;
            if (!int.TryParse(YearBox.Text.Trim(), out year))
                ok &= Fail(YearBox, YearError, YearBox.Text.Trim().Length == 0
                    ? "Укажите год." : "Год — четыре цифры, например 2019.");
            else
                ok &= Check(YearBox, YearError, () => Worker.ValidateHireYear(year));

            if (!ok)
            {
                FocusFirstInvalid();
                return;
            }

            if (_editing == null)
            {
                var worker = new Worker(NameBox.Text, PositionBox.Text, salary, year);
                _workers.Add(worker);
                ShowStatus($"{worker.FullName} добавлен(а) в штат.");
                ClearForm();
                RefreshAll();
                NameBox.Focus();
            }
            else
            {
                _editing.Change(NameBox.Text, PositionBox.Text, salary, year);
                ShowStatus($"Изменения сохранены: {_editing.FullName}.");
                Worker saved = _editing;
                RefreshAll();
                StaffGrid.SelectedItem = saved;
            }
        }

        private void CancelEdit()
        {
            StaffGrid.SelectedItem = null; // снимет режим изменения
            SetAddMode();
            NameBox.Focus();
        }

        private void SetAddMode()
        {
            _editing = null;
            FormEyebrow.Text = "НОВЫЙ РАБОТНИК";
            FormTitle.Text = "Добавление в штат";
            SubmitButton.Content = "Добавить в штат";
            CancelButton.Content = "Очистить";
            DeleteButton.Visibility = Visibility.Collapsed;
            ClearForm();
        }

        private void SetEditMode(Worker w)
        {
            _editing = w;
            FormEyebrow.Text = "ИЗМЕНЕНИЕ ДАННЫХ";
            FormTitle.Text = w.FullName;
            SubmitButton.Content = "Сохранить изменения";
            CancelButton.Content = "Отмена";
            DeleteButton.Visibility = Visibility.Visible;
            ClearErrors();
            NameBox.Text = w.FullName;
            PositionBox.Text = w.Position;
            SalaryBox.Text = w.Salary.ToString("N0", Ru.Culture);
            YearBox.Text = w.HireYear.ToString();
        }

        private void ClearForm()
        {
            NameBox.Text = PositionBox.Text = SalaryBox.Text = YearBox.Text = "";
            ClearErrors();
        }

        private void ClearErrors()
        {
            foreach (var (box, err) in FieldPairs())
            {
                box.Style = FieldStyle;
                err.Text = "";
            }
        }

        private IEnumerable<(TextBox, TextBlock)> FieldPairs()
        {
            yield return (NameBox, NameError);
            yield return (PositionBox, PositionError);
            yield return (SalaryBox, SalaryError);
            yield return (YearBox, YearError);
        }

        private void FocusFirstInvalid()
        {
            foreach (var (box, err) in FieldPairs())
            {
                if (err.Text.Length > 0) { box.Focus(); box.SelectAll(); return; }
            }
        }

        private bool Check(TextBox box, TextBlock error, Action validate)
        {
            try { validate(); return true; }
            catch (WorkerValidationException ex) { return Fail(box, error, ex.Message); }
        }

        private bool Fail(TextBox box, TextBlock error, string message)
        {
            box.Style = FieldInvalidStyle;
            error.Text = message;
            return false;
        }

        private static bool TryParseMoney(string text, out decimal value)
        {
            string s = (text ?? "").Replace(" ", "").Replace("\u00A0", "").Replace("\u202F", "")
                                   .Replace("₽", "").Replace(',', '.');
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        private void YearBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ExperienceHint == null) return;
            if (int.TryParse(YearBox.Text, out int y) && YearBox.Text.Length == 4
                && y >= Worker.FirstHireYear && y <= Worker.CurrentYear)
            {
                int exp = Worker.CurrentYear - y;
                ExperienceHint.Text = exp == 0
                    ? $"Принят(а) в {Worker.CurrentYear} году — стаж пока меньше года."
                    : $"Стаж на {Worker.CurrentYear} год: {Ru.Years(exp)}.";
            }
            else
            {
                ExperienceHint.Text = "Стаж посчитается по году поступления.";
            }
        }

        private void DigitsOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void SalaryBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(c => char.IsDigit(c) || c == ' ' || c == ',' || c == '.');
        }

        // ============================ Таблица штата ============================

        private void StaffGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StaffGrid.SelectedItem is Worker w)
                SetEditMode(w);
            else if (_editing != null)
                SetAddMode();
        }

        private void StaffGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && StaffGrid.SelectedItem is Worker)
            {
                DeleteSelected();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && StaffGrid.SelectedItem is Worker)
            {
                NameBox.Focus();
                NameBox.SelectAll();
                e.Handled = true;
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e) => DeleteSelected();

        private void DeleteSelected()
        {
            if (_editing == null) return;

            string name = _editing.FullName;
            var answer = MessageBox.Show(this,
                $"Удалить «{name}» из штата?\n\nКарточка работника будет удалена без возможности восстановления.",
                "Удаление из штата", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes) return;

            _workers.Remove(_editing);
            StaffGrid.SelectedItem = null;
            SetAddMode();
            RefreshAll();
            ShowStatus($"{name} удалён(а) из штата.");

            // Ссылок на объект больше нет — сборщик мусора вызовет деструктор
            Dispatcher.InvokeAsync(CollectGarbage, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }

        private void FilterBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (StaffGrid != null) RefreshGrid();
        }

        private void LoadSampleButton_Click(object sender, RoutedEventArgs e)
        {
            AppendLog("— Загрузка примера штата магазина");

            // Используются разные конструкторы с параметрами
            _workers.Add(new Worker("Соколова М. А.", "Директор магазина", 98000m, 2009));
            _workers.Add(new Worker("Ковалёв Д. С.", "Заместитель директора", 82000m, 2014));
            _workers.Add(new Worker("Григорьев П. А.", "Мерчандайзер", 51000m, 2012));
            _workers.Add(new Worker("Лебедева Е. В.", "Администратор торгового зала", 64000m, 2017));
            _workers.Add(new Worker("Волков И. Н.", "Кладовщик", 49000m, 2016));
            _workers.Add(new Worker("Морозов А. П.", "Старший продавец-консультант", 58000m, 2019));
            _workers.Add(new Worker("Никитина О. Р.", "Кассир", 46000m, 2021));
            _workers.Add(new Worker("Фёдорова К. Д.", "Специалист пункта выдачи заказов", 47000m, 2023));
            _workers.Add(new Worker("Орлов С. Е.", "Продавец-консультант", 52000m));
            _workers.Add(new Worker("Белова Т. И.", "Продавец-консультант"));

            RefreshAll();
            ShowStatus("Загружен пример штата: 10 работников.");
        }

        // ============================ Обновление экрана ============================

        private void RefreshAll()
        {
            RefreshGrid();

            int count = _workers.Count;
            HeadCountText.Text = count.ToString();
            HeadCountLabel.Text = $"{Ru.Plural(count, "работник", "работника", "работников")}\nв штате";
            UpdateAlive();

            if (TrackView.Visibility == Visibility.Visible) RunSearch(animate: false);
        }

        private void RefreshGrid()
        {
            string filter = FilterBox.Text.Trim();
            List<Worker> visible = filter.Length == 0
                ? new List<Worker>(_workers)
                : _workers.Where(w => w.FullName.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();

            Worker keep = _editing;
            StaffGrid.ItemsSource = visible;
            if (keep != null && visible.Contains(keep)) StaffGrid.SelectedItem = keep;

            bool empty = visible.Count == 0;
            EmptyState.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            if (_workers.Count == 0)
            {
                EmptyTitle.Text = "В штате пока никого нет";
                EmptyText.Text = "Заполните карточку слева или загрузите пример штата магазина, чтобы сразу посмотреть поиск по стажу.";
                LoadSampleButton.Visibility = Visibility.Visible;
            }
            else
            {
                EmptyTitle.Text = "Никого не нашлось";
                EmptyText.Text = $"В штате нет фамилии, содержащей «{filter}». Проверьте написание или очистите поиск.";
                LoadSampleButton.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowStatus(string text)
        {
            StatusText.Text = text;
            StatusText.Foreground = (System.Windows.Media.Brush)FindResource("Infield");
            var fade = new DoubleAnimation(0.4, 1, TimeSpan.FromMilliseconds(260));
            StatusText.BeginAnimation(OpacityProperty, fade);
        }

        // ============================ Поиск по стажу ============================

        private void ShowButton_Click(object sender, RoutedEventArgs e) => RunSearch(animate: true);

        private void YearsBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { RunSearch(animate: true); e.Handled = true; }
            else if (e.Key == Key.Up) { Step(+1); e.Handled = true; }
            else if (e.Key == Key.Down) { Step(-1); e.Handled = true; }
        }

        private void YearsBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (YearsWord == null) return;
            if (int.TryParse(YearsBox.Text, out int n)) YearsWord.Text = Ru.YearsAfterMore(n);
        }

        private void StepUp_Click(object sender, RoutedEventArgs e) => Step(+1);
        private void StepDown_Click(object sender, RoutedEventArgs e) => Step(-1);

        private void Step(int delta)
        {
            int n = int.TryParse(YearsBox.Text, out int v) ? v : _threshold;
            n = Math.Max(0, Math.Min(60, n + delta));
            YearsBox.Text = n.ToString();
            YearsBox.CaretIndex = YearsBox.Text.Length;
            RunSearch(animate: false);
        }

        /// <summary>
        /// Главное действие задания: вывести фамилии работников, чей стаж больше введённого значения,
        /// а если таких нет — сообщить об этом.
        /// </summary>
        private void RunSearch(bool animate)
        {
            if (!int.TryParse(YearsBox.Text.Trim(), out int n) || n < 0 || n > 60)
            {
                YearsError.Text = "Введите целое число лет от 0 до 60.";
                YearsBox.Style = FieldInvalidStyle;
                return;
            }
            YearsError.Text = "";
            YearsBox.Style = FieldStyle;
            _threshold = n;

            List<Worker> found = Worker.FindByExperience(_workers, n);

            if (_workers.Count == 0)
            {
                ResultTitle.Text = "Штат пуст";
                ResultSubtitle.Text = "Добавьте работников на вкладке «Штат» — тогда здесь появятся их фамилии.";
                ResultList.ItemsSource = null;
            }
            else if (found.Count == 0)
            {
                ResultTitle.Text = "Таких работников нет";
                ResultSubtitle.Text = $"Ни у кого из {_workers.Count} {Ru.Plural(_workers.Count, "работника", "работников", "работников")} " +
                                      $"стаж не превышает {n} {Ru.YearsAfterMore(n)}. Уменьшите значение, чтобы увидеть ближайших.";
                ResultList.ItemsSource = null;
            }
            else
            {
                ResultTitle.Text = $"{found.Count} {Ru.Plural(found.Count, "работник", "работника", "работников")}";
                ResultSubtitle.Text = $"со стажем больше {n} {Ru.YearsAfterMore(n)} из {_workers.Count} в штате";
                ResultList.ItemsSource = found.OrderByDescending(w => w.Experience)
                                              .Select(w => new ResultRow(w)).ToList();
            }

            TrackEmpty.Visibility = _workers.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            DrawTrack(animate && SystemParameters.ClientAreaAnimation);
        }

        private void TrackScroll_SizeChanged(object sender, SizeChangedEventArgs e) => DrawTrack(false);

        private void DrawTrack(bool animate)
        {
            double width = TrackScroll.ViewportWidth > 0 ? TrackScroll.ViewportWidth : TrackScroll.ActualWidth;
            TrackRenderer.Render(TrackCanvas, _workers, _threshold, width - 16, animate);
        }

        // ============================ Журнал объектов ============================

        /// <summary>Сообщение от класса Worker. Деструктор вызывается из потока сборщика мусора.</summary>
        private void OnWorkerTrace(string message)
        {
            var dispatcher = Dispatcher;
            if (dispatcher.HasShutdownStarted) return;

            if (dispatcher.CheckAccess()) AppendLog(message);
            else dispatcher.InvokeAsync(() => AppendLog(message));
        }

        private void AppendLog(string message)
        {
            _log.Add(new LogEntry(message));
            while (_log.Count > 300) _log.RemoveAt(0);
            UpdateAlive();
            LogScroll.ScrollToEnd();
        }

        private void UpdateAlive()
        {
            if (AliveText == null) return;
            int alive = Worker.AliveCount;
            AliveText.Text = $"в памяти: {alive} {Ru.Plural(alive, "объект", "объекта", "объектов")}";
        }

        private void DemoButton_Click(object sender, RoutedEventArgs e)
        {
            AppendLog("— Проверка: создаём временные объекты разными конструкторами");
            CreateTemporaryWorkers();
            AppendLog("— Ссылок на временные объекты больше нет, запускаем сборщик мусора");
            CollectGarbage();
        }

        /// <summary>Объекты живут только внутри метода, после выхода из него становятся мусором.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void CreateTemporaryWorkers()
        {
            var byDefault = new Worker();
            AppendLog("   " + byDefault);

            var newcomer = new Worker("Тестов Т. Т.", "Стажёр");
            AppendLog("   " + newcomer);

            var copy = new Worker(newcomer);
            copy.ChangePosition("Продавец-консультант");
            copy.ChangeSalary(50000m);
            AppendLog("   " + copy);
        }

        private void GcButton_Click(object sender, RoutedEventArgs e)
        {
            AppendLog("— Запуск сборщика мусора");
            CollectGarbage();
        }

        private void CollectGarbage()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Dispatcher.InvokeAsync(UpdateAlive, System.Windows.Threading.DispatcherPriority.Background);
        }
    }
}
