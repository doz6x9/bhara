using System.Globalization;
using Bhara.Core.Models;
using ClosedXML.Excel;

namespace Bhara.Core.Excel;

/// <summary>Reads cell values the way the landlord may have typed them in Excel.</summary>
internal static class Cells
{
    public static XLCellValue Raw(IXLCell cell)
    {
        try
        {
            return cell.HasFormula ? cell.CachedValue : cell.Value;
        }
        catch
        {
            return cell.CachedValue;
        }
    }

    public static string Text(IXLCell cell)
    {
        var v = Raw(cell);
        return v.Type switch
        {
            XLDataType.Text => v.GetText().Trim(),
            XLDataType.Number => v.GetNumber().ToString("0.##########", CultureInfo.InvariantCulture),
            XLDataType.DateTime => v.GetDateTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            XLDataType.Boolean => v.GetBoolean() ? "TRUE" : "FALSE",
            _ => "",
        };
    }

    public static bool IsBlank(IXLCell cell) => Text(cell).Length == 0;

    public static bool TryNumber(IXLCell cell, out long value)
    {
        value = 0;
        var v = Raw(cell);
        switch (v.Type)
        {
            case XLDataType.Number:
                value = (long)Math.Round(v.GetNumber(), MidpointRounding.AwayFromZero);
                return true;
            case XLDataType.Text:
                return Bangla.TryParseNumber(v.GetText(), out value);
            default:
                return false;
        }
    }

    public static bool TryDate(IXLCell cell, out DateOnly value)
    {
        value = default;
        var v = Raw(cell);
        switch (v.Type)
        {
            case XLDataType.DateTime:
                value = DateOnly.FromDateTime(v.GetDateTime());
                return true;
            case XLDataType.Number:
                return TryFromSerial(v.GetNumber(), out value);
            case XLDataType.Text:
                return Bangla.TryParseDate(v.GetText(), out value);
            default:
                return false;
        }
    }

    public static bool TryMonth(IXLCell cell, out YearMonth value)
    {
        value = default;
        var v = Raw(cell);
        switch (v.Type)
        {
            case XLDataType.DateTime:
                value = YearMonth.From(v.GetDateTime());
                return true;
            case XLDataType.Number when TryFromSerial(v.GetNumber(), out var d):
                value = YearMonth.From(d);
                return true;
            case XLDataType.Text:
                var text = v.GetText();
                if (YearMonth.TryParse(text, out value)) return true;
                if (Bangla.TryParseDate(text, out var date))
                {
                    value = YearMonth.From(date);
                    return true;
                }
                return false;
            default:
                return false;
        }
    }

    /// <summary>Excel stores dates as a day count (1900 system).</summary>
    private static bool TryFromSerial(double serial, out DateOnly value)
    {
        value = default;
        if (serial < 1 || serial > 2_958_465) return false;
        value = DateOnly.FromDateTime(DateTime.FromOADate(serial));
        return true;
    }
}
