using System.Globalization;
using System.Windows.Data;
using System;

namespace WpfApp1.Helpers
{
    public class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type t, object p, CultureInfo c)
            => value is bool b ? !b : true;

        public object ConvertBack(object value, Type t, object p, CultureInfo c)
            => value is bool b ? !b : true;
    }
}