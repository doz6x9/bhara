namespace Bhara.Core;

/// <summary>An error whose message is written in Bangla and can be shown to the landlord as-is.</summary>
public class BharaException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The Excel file is open in Excel (or another program), so it can't be saved.</summary>
public sealed class ExcelLockedException()
    : BharaException("এক্সেল ফাইলটি এখন খোলা আছে। ফাইলটি এক্সেলে বন্ধ করে আবার \"সংরক্ষণ\" চাপুন।");

/// <summary>The Excel file can't be read, or a required column or sheet is missing.</summary>
public sealed class ExcelFormatException(string message, Exception? inner = null) : BharaException(message, inner);

/// <summary>A document (NID picture, certificate) was refused.</summary>
public sealed class DocumentException(string message) : BharaException(message);
