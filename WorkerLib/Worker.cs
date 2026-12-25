using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace Sportmaster.Staff
{
    /// <summary>
    /// Класс WORKER — работник магазина ООО «Спортмастер».
    /// Поля: фамилия и инициалы, должность, зарплата, год поступления на работу.
    /// </summary>
    public class Worker
    {
        // ---------------- Константы организации ----------------

        /// <summary>Организация, на базе которой ведётся учёт.</summary>
        public const string Organization = "ООО «Спортмастер»";

        /// <summary>Год основания компании — раньше этого года поступить на работу нельзя.</summary>
        public const int FirstHireYear = 1992;

        /// <summary>Условный стартовый оклад нового работника, ₽ в месяц.</summary>
        public const decimal StartSalary = 45000m;

        /// <summary>Верхняя граница зарплаты для проверки ввода, ₽ в месяц.</summary>
        public const decimal MaxSalary = 10000000m;

        // ---------------- Служебные статические члены ----------------

        private static int _aliveCount;

        /// <summary>
        /// Сообщения о работе конструкторов, деструктора и методов изменения.
        /// Деструктор вызывается сборщиком мусора в отдельном потоке.
        /// </summary>
        public static event Action<string> Trace;

        /// <summary>Сколько объектов Worker сейчас находится в памяти.</summary>
        public static int AliveCount => Volatile.Read(ref _aliveCount);

        /// <summary>Текущий год, от которого считается стаж.</summary>
        public static int CurrentYear => DateTime.Today.Year;

        // ---------------- Поля класса ----------------

        private string _fullName;   // фамилия и инициалы работника
        private string _position;   // название занимаемой должности
        private decimal _salary;    // зарплата, ₽ в месяц
        private int _hireYear;      // год поступления на работу
        private bool _constructed;  // объект создан без ошибок

        // ---------------- Конструкторы ----------------

        /// <summary>Конструктор по умолчанию.</summary>
        public Worker()
            : this("Новый работник", "Стажёр", 0m, CurrentYear, "по умолчанию") { }

        /// <summary>Конструктор с параметрами: новый работник со стартовым окладом, принят в этом году.</summary>
        public Worker(string fullName, string position)
            : this(fullName, position, StartSalary, CurrentYear, "с параметрами (ФИО, должность)") { }

        /// <summary>Конструктор с параметрами: работник принят в этом году.</summary>
        public Worker(string fullName, string position, decimal salary)
            : this(fullName, position, salary, CurrentYear, "с параметрами (ФИО, должность, зарплата)") { }

        /// <summary>Конструктор с параметрами: все поля.</summary>
        public Worker(string fullName, string position, decimal salary, int hireYear)
            : this(fullName, position, salary, hireYear, "с параметрами (все поля)") { }

        /// <summary>Конструктор копирования.</summary>
        public Worker(Worker other)
            : this(RequireNotNull(other)._fullName, other._position, other._salary, other._hireYear, "копирования") { }

        private Worker(string fullName, string position, decimal salary, int hireYear, string kind)
        {
            _fullName = ValidateFullName(fullName);
            _position = ValidatePosition(position);
            _salary = ValidateSalary(salary);
            _hireYear = ValidateHireYear(hireYear);

            _constructed = true;
            Interlocked.Increment(ref _aliveCount);
            Report($"Конструктор {kind}: создан объект «{_fullName}»");
        }

        // ---------------- Деструктор ----------------

        /// <summary>Деструктор (финализатор): вызывается сборщиком мусора перед удалением объекта.</summary>
        ~Worker()
        {
            if (!_constructed) return; // конструктор завершился ошибкой — объекта как бы не было

            Interlocked.Decrement(ref _aliveCount);
            Report($"Деструктор: объект «{_fullName}» удалён из памяти");
        }

        // ---------------- Свойства (доступ к полям) ----------------

        public string FullName
        {
            get => _fullName;
            set => _fullName = ValidateFullName(value);
        }

        public string Position
        {
            get => _position;
            set => _position = ValidatePosition(value);
        }

        public decimal Salary
        {
            get => _salary;
            set => _salary = ValidateSalary(value);
        }

        public int HireYear
        {
            get => _hireYear;
            set => _hireYear = ValidateHireYear(value);
        }

        /// <summary>Фамилия без инициалов.</summary>
        public string Surname
        {
            get
            {
                int space = _fullName.IndexOf(' ');
                return space < 0 ? _fullName : _fullName.Substring(0, space);
            }
        }

        /// <summary>Инициалы (всё, что после фамилии).</summary>
        public string Initials
        {
            get
            {
                int space = _fullName.IndexOf(' ');
                return space < 0 ? string.Empty : _fullName.Substring(space + 1);
            }
        }

        /// <summary>Стаж работы в организации на текущий год, полных лет.</summary>
        public int Experience => GetExperience(CurrentYear);

        // ---------------- Методы изменения полей ----------------

        /// <summary>Изменяет все поля сразу. Если хоть одно значение неверно, объект не меняется.</summary>
        public void Change(string fullName, string position, decimal salary, int hireYear)
        {
            string newName = ValidateFullName(fullName);
            string newPosition = ValidatePosition(position);
            decimal newSalary = ValidateSalary(salary);
            int newYear = ValidateHireYear(hireYear);

            _fullName = newName;
            _position = newPosition;
            _salary = newSalary;
            _hireYear = newYear;

            Report($"Изменение: данные работника «{_fullName}» обновлены");
        }

        /// <summary>Перевод на другую должность.</summary>
        public void ChangePosition(string newPosition)
        {
            Position = newPosition;
            Report($"Изменение: у «{_fullName}» новая должность «{_position}»");
        }

        /// <summary>Изменение зарплаты.</summary>
        public void ChangeSalary(decimal newSalary)
        {
            Salary = newSalary;
            Report($"Изменение: зарплата «{_fullName}» теперь {_salary.ToString("N0", Ru)} ₽");
        }

        // ---------------- Методы отображения полей ----------------

        /// <summary>Отображение всех полей класса в виде карточки.</summary>
        public string Display()
        {
            return
                $"Работник:        {_fullName}{Environment.NewLine}" +
                $"Должность:       {_position}{Environment.NewLine}" +
                $"Зарплата:        {_salary.ToString("N0", Ru)} ₽{Environment.NewLine}" +
                $"Год поступления: {_hireYear}{Environment.NewLine}" +
                $"Стаж:            {Experience} (полных лет)";
        }

        /// <summary>Краткое отображение в одну строку.</summary>
        public override string ToString()
        {
            return $"{_fullName}, {_position}, {_salary.ToString("N0", Ru)} ₽, с {_hireYear} г.";
        }

        // ---------------- Методы согласно заданию ----------------

        /// <summary>Стаж на указанный год, полных лет.</summary>
        public int GetExperience(int onYear)
        {
            int years = onYear - _hireYear;
            return years < 0 ? 0 : years;
        }

        /// <summary>Превышает ли стаж работы в организации заданное число лет.</summary>
        public bool HasExperienceOver(int years)
        {
            return Experience > years;
        }

        /// <summary>
        /// Выбирает из списка работников тех, чей стаж превышает заданное значение.
        /// Пустой результат означает, что таких работников нет.
        /// </summary>
        public static List<Worker> FindByExperience(IEnumerable<Worker> workers, int years)
        {
            if (workers == null) throw new ArgumentNullException(nameof(workers));

            var result = new List<Worker>();
            foreach (Worker w in workers)
            {
                if (w.HasExperienceOver(years))
                    result.Add(w);
            }
            return result;
        }

        // ---------------- Проверка значений ----------------

        /// <summary>Проверяет фамилию и инициалы, возвращает нормализованную строку.</summary>
        public static string ValidateFullName(string value)
        {
            string s = CollapseSpaces(value);
            if (s.Length == 0)
                throw new WorkerValidationException(nameof(FullName), "Укажите фамилию и инициалы.");
            if (s.Length > 60)
                throw new WorkerValidationException(nameof(FullName), "Слишком длинно: не больше 60 символов.");
            if (!char.IsLetter(s[0]))
                throw new WorkerValidationException(nameof(FullName), "Фамилия должна начинаться с буквы.");
            foreach (char c in s)
            {
                if (!char.IsLetter(c) && c != ' ' && c != '.' && c != '-')
                    throw new WorkerValidationException(nameof(FullName), "Допустимы только буквы, пробел, точка и дефис.");
            }
            return s;
        }

        public static string ValidatePosition(string value)
        {
            string s = CollapseSpaces(value);
            if (s.Length == 0)
                throw new WorkerValidationException(nameof(Position), "Укажите должность.");
            if (s.Length > 60)
                throw new WorkerValidationException(nameof(Position), "Слишком длинно: не больше 60 символов.");
            return s;
        }

        public static decimal ValidateSalary(decimal value)
        {
            if (value < 0)
                throw new WorkerValidationException(nameof(Salary), "Зарплата не может быть отрицательной.");
            if (value > MaxSalary)
                throw new WorkerValidationException(nameof(Salary), "Слишком большая сумма — проверьте ввод.");
            return decimal.Round(value, 2);
        }

        public static int ValidateHireYear(int value)
        {
            if (value < FirstHireYear)
                throw new WorkerValidationException(nameof(HireYear), $"Компания работает с {FirstHireYear} года.");
            if (value > CurrentYear)
                throw new WorkerValidationException(nameof(HireYear), $"Год не может быть позже {CurrentYear}.");
            return value;
        }

        // ---------------- Вспомогательное ----------------

        private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

        private static string CollapseSpaces(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            return string.Join(" ", value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        }

        private static Worker RequireNotNull(Worker other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            return other;
        }

        private static void Report(string message)
        {
            Trace?.Invoke(message);
        }
    }

    /// <summary>Ошибка в данных работника: какое поле и что с ним не так.</summary>
    public class WorkerValidationException : Exception
    {
        public string Field { get; }

        public WorkerValidationException(string field, string message) : base(message)
        {
            Field = field;
        }
    }
}
