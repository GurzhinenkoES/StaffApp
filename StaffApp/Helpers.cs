using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Sportmaster.Staff;

namespace StaffApp
{
    /// <summary>Склонение слов после чисел.</summary>
    public static class Ru
    {
        public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ru-RU");

        /// <summary>1 год, 2 года, 5 лет.</summary>
        public static string Plural(int n, string one, string few, string many)
        {
            n = Math.Abs(n);
            int n100 = n % 100, n10 = n % 10;
            if (n100 >= 11 && n100 <= 14) return many;
            if (n10 == 1) return one;
            if (n10 >= 2 && n10 <= 4) return few;
            return many;
        }

        /// <summary>«7 лет», «1 год», «3 года».</summary>
        public static string Years(int n) => $"{n} {Plural(n, "год", "года", "лет")}";

        /// <summary>Слово после «больше N»: больше 1 года, больше 5 лет.</summary>
        public static string YearsAfterMore(int n) => (n % 10 == 1 && n % 100 != 11) ? "года" : "лет";

        public static string Money(decimal value) => value.ToString("N0", Culture) + " ₽";
    }

    public class YearsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is int n ? Ru.Years(n) : string.Empty;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    public class MoneyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is decimal d ? Ru.Money(d) : string.Empty;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    /// <summary>Строка в списке результатов поиска по стажу.</summary>
    public class ResultRow
    {
        public ResultRow(Worker w)
        {
            Surname = w.Surname;
            Initials = w.Initials;
            Position = w.Position;
            ExperienceText = Ru.Years(w.Experience);
        }

        public string Surname { get; }
        public string Initials { get; }
        public string Position { get; }
        public string ExperienceText { get; }
    }

    /// <summary>Строка журнала объектов.</summary>
    public class LogEntry
    {
        private static readonly Brush Normal = Frozen("#36424B");
        private static readonly Brush Created = Frozen("#24734F");
        private static readonly Brush Destroyed = Frozen("#94371F");
        private static readonly Brush Note = Frozen("#66727C");

        public LogEntry(string text)
        {
            Time = DateTime.Now.ToString("HH:mm:ss");
            Text = text;
            if (text.StartsWith("Конструктор")) Brush = Created;
            else if (text.StartsWith("Деструктор")) Brush = Destroyed;
            else if (text.StartsWith("—")) Brush = Note;
            else Brush = Normal;
        }

        public string Time { get; }
        public string Text { get; }
        public Brush Brush { get; }

        private static Brush Frozen(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }
    }
}
