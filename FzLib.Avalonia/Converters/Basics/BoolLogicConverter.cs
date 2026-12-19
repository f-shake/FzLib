using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;

namespace FzLib.Avalonia.Converters
{
    public class BoolLogicConverter : IMultiValueConverter
    {
        public LogicalOperator Operator { get; set; } = LogicalOperator.And;

        public NullOrUnsetHandling NullOrUnsetBehavior { get; set; } = NullOrUnsetHandling.ReturnFalse;

        public enum LogicalOperator
        {
            And,
            Or,
            Nor,
            Xor,
            Nand,
            Xnor
        }

        public enum NullOrUnsetHandling
        {
            ReturnTrue,
            ReturnFalse,
            SeenAsTrue,
            SeenAsFalse,
            ThrowException
        }

        public object Convert(IList<object> values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Count == 0)
            {
                return false;
            }

            List<bool> booleanValues = new List<bool>(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                if (values[i] is bool boolValue)
                {
                    booleanValues.Add(boolValue);
                    continue;
                }

                if (values[i] is null || values[i] == AvaloniaProperty.UnsetValue)
                {
                    switch (NullOrUnsetBehavior)
                    {
                        case NullOrUnsetHandling.ReturnTrue:
                            return true;
                        case NullOrUnsetHandling.ReturnFalse:
                            return false;
                        case NullOrUnsetHandling.SeenAsTrue:
                            booleanValues.Add(true);
                            break;
                        case NullOrUnsetHandling.SeenAsFalse:
                            booleanValues.Add(false);
                            break;
                        case NullOrUnsetHandling.ThrowException:
                            throw new ArgumentException($"values[{i}]为空", nameof(values));
                        default:
                            throw new ArgumentOutOfRangeException();
                    }

                    continue;
                }

                throw new ArgumentException($"values[{i}]不为bool类型", nameof(values));
            }

            return Operator switch
            {
                LogicalOperator.And => booleanValues.All(v => v),
                LogicalOperator.Or => booleanValues.Any(v => v),
                LogicalOperator.Nor => !booleanValues.Any(v => v),
                LogicalOperator.Xor => booleanValues.Aggregate(false, (a, b) => a ^ b),
                LogicalOperator.Nand => !booleanValues.All(v => v),
                LogicalOperator.Xnor => !booleanValues.Aggregate(false, (a, b) => a ^ b),
                _ => throw new ArgumentOutOfRangeException(nameof(Operator))
            };
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
