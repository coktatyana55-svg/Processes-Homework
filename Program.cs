using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

// EN: Child mode runs in a separate OS process.
// UK: Дочірній режим виконується в окремому процесі ОС.
Console.OutputEncoding = Encoding.UTF8;
if (args.Length > 0)
    return RunChild(args);

while (true)
{
    Console.WriteLine("\n1. Очікування процесу\n2. Очікування або завершення\n3. Калькулятор\n4. Пошук слова\n0. Вихід");
    switch (Console.ReadLine())
    {
        case "1": Task1(); break;
        case "2": Task2(); break;
        case "3": Task3(); break;
        case "4": Task4(); break;
        case "0":
        case null: return 0;
        default: Console.WriteLine("Оберіть 0–4."); break;
    }
}

/*
Завдання 1
Розробіть додаток, який уміє запускати дочірній процес і очікувати його завершення.
Коли дочірній процес завершено, батьківський додаток має відобразити код завершення.
*/
static void Task1()
{
    // EN: Wait for the child before reading its exit code.
    // UK: Очікуємо завершення дочірнього процесу перед читанням коду.
    using var child = StartChild("work", "2", "7");
    child.WaitForExit();
    Console.WriteLine($"Код завершення: {child.ExitCode}");
}

/*
Завдання 2
Розробіть додаток, який вміє запускати дочірній процес. Залежно від вибору користувача
батьківський застосунок має очікувати завершення дочірнього процесу та відображати
код завершення або примусово завершувати роботу дочірнього процесу.
*/
static void Task2()
{
    Console.WriteLine("1 — очікувати; 2 — примусово завершити:");
    string? choice = Console.ReadLine();
    if (choice is not ("1" or "2"))
    {
        Console.WriteLine("Некоректний вибір.");
        return;
    }

    using var child = StartChild("work", "5", "0");
    if (choice == "2")
    {
        // EN: Kill only the child created by this application.
        // UK: Завершуємо лише створений цим застосунком процес.
        try { child.Kill(); }
        catch (InvalidOperationException) when (child.HasExited) { }
    }

    child.WaitForExit();
    Console.WriteLine($"Код завершення: {child.ExitCode}");
}

/*
Завдання 3
Розробіть додаток, який вміє запускати дочірній процес і передавати йому аргументи
командного рядка. Як аргументи мають бути два числа й операція, яку необхідно виконати.
Наприклад, аргументи:
7
3
+
Дочірній процес має відобразити аргументи і вивести результат додавання 10 на екран.
*/
static void Task3()
{
    Console.Write("Перше число (наприклад, 7): ");
    string? first = Console.ReadLine();
    Console.Write("Друге число (наприклад, 3): ");
    string? second = Console.ReadLine();
    Console.Write("Операція (+, -, *, /): ");
    string? operation = Console.ReadLine();
    if (first is null || second is null || operation is null) return;

    using var child = StartChild("calculate", first, second, operation);
    child.WaitForExit();
    Console.WriteLine($"Код завершення: {child.ExitCode}");
}

/*
Завдання 4
Розробіть додаток, який вміє запускати дочірній процес і передавати йому аргументи
командного рядка. Як аргументи мають бути шлях до файлу та слово для пошуку.
Наприклад, аргументи:
E:\someFolder
bicycle
Дочірній процес має відобразити кількість разів, скільки слово bicycle зустрічається у файлі.
*/
static void Task4()
{
    Console.Write("Шлях до текстового файлу: ");
    string? path = Console.ReadLine();
    Console.Write("Слово для пошуку: ");
    string? word = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(word)) return;

    using var child = StartChild("search", path, word);
    child.WaitForExit();
    Console.WriteLine($"Код завершення: {child.ExitCode}");
}

// EN: ArgumentList preserves spaces and passes arguments without shell parsing.
// UK: ArgumentList зберігає пробіли та передає аргументи без командної оболонки.
static Process StartChild(params string[] arguments)
{
    string executable = Environment.ProcessPath
        ?? throw new InvalidOperationException("Не вдалося визначити шлях до застосунку.");
    var info = new ProcessStartInfo(executable) { UseShellExecute = false };
    if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        info.ArgumentList.Add(typeof(Program).Assembly.Location);
    foreach (string argument in arguments)
        info.ArgumentList.Add(argument);
    return Process.Start(info) ?? throw new InvalidOperationException("Не вдалося запустити процес.");
}

static int RunChild(string[] arguments)
{
    try
    {
        switch (arguments[0])
        {
            case "work" when arguments.Length == 3:
                Console.WriteLine($"Дочірній процес PID: {Environment.ProcessId}");
                Thread.Sleep(TimeSpan.FromSeconds(int.Parse(arguments[1], CultureInfo.InvariantCulture)));
                return int.Parse(arguments[2], CultureInfo.InvariantCulture);

            case "calculate" when arguments.Length == 4:
                return Calculate(arguments[1], arguments[2], arguments[3]);

            case "search" when arguments.Length == 3:
                return CountWord(arguments[1], arguments[2]);

            default:
                Console.Error.WriteLine("Некоректні аргументи.");
                return 1;
        }
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                               FormatException or OverflowException or ArgumentException)
    {
        Console.Error.WriteLine($"Помилка: {ex.Message}");
        return 1;
    }
}

// EN: Perform the requested operation in the child process.
// UK: Виконуємо задану арифметичну операцію в дочірньому процесі.
static int Calculate(string first, string second, string operation)
{
    Console.WriteLine($"Аргументи: {first}, {second}, {operation}");
    if (!decimal.TryParse(first, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal a) ||
        !decimal.TryParse(second, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal b))
    {
        Console.Error.WriteLine("Введіть числа (десятковий роздільник — крапка).");
        return 1;
    }
    if (operation is not ("+" or "-" or "*" or "/") || (operation == "/" && b == 0))
    {
        Console.Error.WriteLine("Некоректна операція або ділення на нуль.");
        return 1;
    }
    decimal result = operation switch
    {
        "+" => a + b,
        "-" => a - b,
        "*" => a * b,
        "/" => a / b,
        _ => throw new InvalidOperationException()
    };
    Console.WriteLine($"Результат: {result.ToString(CultureInfo.InvariantCulture)}");
    return 0;
}

// EN: Count complete words case-insensitively, escaping regex metacharacters.
// UK: Рахуємо цілі слова без урахування регістру, екрануємо спецсимволи.
static int CountWord(string path, string word)
{
    if (string.IsNullOrWhiteSpace(word))
    {
        Console.Error.WriteLine("Слово не може бути порожнім.");
        return 1;
    }
    string text = File.ReadAllText(path);
    string pattern = $@"(?<!\w){Regex.Escape(word)}(?!\w)";
    int count = Regex.Matches(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Count;
    Console.WriteLine($"Слово «{word}» зустрічається {count} раз(ів).");
    return 0;
}
