using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace FzLib.Avalonia.Converters
{
    /// <summary>
    /// DateTime和String互转。
    /// </summary>
    public class DateTimeConverter : IValueConverter
    {
        public string Format { get; set; } = "yyyy-MM-dd HH:mm:ss";

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
            {
                return null;
            }

            string format = parameter as string ?? Format;
            CultureInfo effectiveCulture = culture ?? CultureInfo.CurrentCulture;
            if (value is DateTime dateTime)
            {
                return dateTime.ToString(format, effectiveCulture);
            }
            if (value is DateTimeOffset dateTimeOffset)
            {
                return dateTimeOffset.ToString(format, effectiveCulture);
            }
            throw new Exception("绑定源必须为DateTime");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
            {
                return null;
            }

            if (value is string str)
            {
                string format = parameter as string ?? Format;
                CultureInfo effectiveCulture = culture ?? CultureInfo.CurrentCulture;
                if (targetType == typeof(DateTimeOffset) || targetType == typeof(DateTimeOffset?))
                {
                    if (DateTimeOffset.TryParseExact(str, format, effectiveCulture, DateTimeStyles.None,
                        out DateTimeOffset exactOffset))
                    {
                        return exactOffset;
                    }
                    if (DateTimeOffset.TryParse(str, effectiveCulture, DateTimeStyles.None, out DateTimeOffset parsedOffset))
                    {
                        return parsedOffset;
                    }
                }
                if (DateTime.TryParseExact(str, format, effectiveCulture, DateTimeStyles.None, out DateTime exact))
                {
                    return exact;
                }
                if (DateTime.TryParse(str, effectiveCulture, DateTimeStyles.None, out DateTime parsed))
                {
                    return parsed;
                }
                return new BindingNotification(
                    new InvalidOperationException("无效的日期时间格式"),
                    BindingErrorType.Error);
            }
            throw new Exception("绑定目标必须为String");
        }
    }
}
