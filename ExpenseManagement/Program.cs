using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.Json;

class Expense
{
    public int Id { get; set; }
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public string PaymentMode { get; set; } = "";
    public DateTime Date { get; set; }
}

class Program
{
    static List<Expense> expenses = new List<Expense>();

    static string filePath = "expenses.json";
    static string budgetPath = "budget.txt";
    static string csvPath = "expenses_export.csv";

    static int nextId = 1;
    static decimal monthlyBudget = 0; // 0 = no budget set

    static readonly string[] PaymentModes = { "UPI", "Cash", "Card" };

    static string categoriesPath = "categories.txt";

    // Default categories (user can add more with "Add New")
    static List<string> categories = new List<string>
    {
        "Education",
        "Rent / Housing",
        "Groceries",
        "Utilities",
        "Food & Dining",
        "Shopping",
        "Entertainment",
        "Travel",
        "Subscriptions",
        "Healthcare",
        "Personal Care",
        "Investments",
        "Transfers",
        "Other"
    };

    static void Main(string[] args)
    {
        LoadExpenses();
        LoadBudget();
        LoadCategories();

        int choice;

        do
        {
            Console.Clear();

            Console.WriteLine("====================================");
            Console.WriteLine("       EXPENSE MANAGEMENT SYSTEM");
            Console.WriteLine("====================================");
            ShowBudgetStatusLine();
            Console.WriteLine("1.  Add Expense");
            Console.WriteLine("2.  View All Expenses");
            Console.WriteLine("3.  Search Expense");
            Console.WriteLine("4.  Edit Expense");
            Console.WriteLine("5.  Delete Expense");
            Console.WriteLine("6.  Total Expense Report");
            Console.WriteLine("7.  Payment Mode Report");
            Console.WriteLine("8.  Category Summary");
            Console.WriteLine("9.  Monthly Report");
            Console.WriteLine("10. Sort Expenses");
            Console.WriteLine("11. Filter by Date Range");
            Console.WriteLine("12. Set Monthly Budget");
            Console.WriteLine("13. Export to CSV");
            Console.WriteLine("14. Exit");
            Console.WriteLine("====================================");

            choice = ReadInt("Enter your choice: ");

            switch (choice)
            {
                case 1: AddExpense(); break;
                case 2: ViewExpenses(); break;
                case 3: SearchExpense(); break;
                case 4: EditExpense(); break;
                case 5: DeleteExpense(); break;
                case 6: TotalExpense(); break;
                case 7: PaymentReport(); break;
                case 8: CategorySummary(); break;
                case 9: MonthlyReport(); break;
                case 10: SortExpenses(); break;
                case 11: FilterByDateRange(); break;
                case 12: SetBudget(); break;
                case 13: ExportToCsv(); break;
                case 14:
                    SaveExpenses();
                    Console.WriteLine("Thank you!");
                    break;
                default:
                    Console.WriteLine("Invalid choice!");
                    break;
            }

            if (choice != 14)
            {
                Console.WriteLine("\nPress Enter to continue...");
                Console.ReadLine();
            }

        } while (choice != 14);
    }

    // ---------- 1. ADD ----------
    static void AddExpense()
    {
        Console.WriteLine("\n--- ADD EXPENSE ---");

        Expense e = new Expense();

        e.Id = nextId++;
        e.Category = ReadCategory();
        e.Description = ReadRequired("Enter description: ");
        e.Amount = ReadAmount("Enter amount: ");
        e.PaymentMode = ReadPaymentMode();
        e.Date = ReadDateOrToday("Enter date (dd-MM-yyyy) or press Enter for today: ");

        expenses.Add(e);
        SaveExpenses();

        Console.WriteLine("\nExpense added successfully!");
        CheckBudgetWarning(e.Date);
    }

    // ---------- 2. VIEW ----------
    static void ViewExpenses()
    {
        Console.WriteLine("\n--- ALL EXPENSES ---");
        DisplayList(expenses);
    }

    static void DisplayList(List<Expense> list)
    {
        if (list.Count == 0)
        {
            Console.WriteLine("No expenses available.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("{0,-4} {1,-12} {2,-15} {3,-22} {4,12} {5,-7}",
            "ID", "Date", "Category", "Description", "Amount (Rs.)", "Mode");
        Console.WriteLine(new string('-', 78));

        foreach (Expense e in list)
        {
            Console.WriteLine("{0,-4} {1,-12} {2,-15} {3,-22} {4,12:N2} {5,-7}",
                e.Id,
                e.Date.ToString("dd-MM-yyyy"),
                Truncate(e.Category, 15),
                Truncate(e.Description, 22),
                e.Amount,
                e.PaymentMode);
        }

        Console.WriteLine(new string('-', 78));
        Console.WriteLine("Records: " + list.Count +
            "   Total: Rs. " + list.Sum(x => x.Amount).ToString("N2"));
    }

    static string Truncate(string s, int max)
    {
        return s.Length <= max ? s : s.Substring(0, max - 2) + "..";
    }

    static void DisplayExpense(Expense e)
    {
        Console.WriteLine("\n----------------------------");
        Console.WriteLine("ID          : " + e.Id);
        Console.WriteLine("Category    : " + e.Category);
        Console.WriteLine("Description : " + e.Description);
        Console.WriteLine("Amount      : Rs. " + e.Amount);
        Console.WriteLine("Payment     : " + e.PaymentMode);
        Console.WriteLine("Date        : " + e.Date.ToString("dd-MM-yyyy"));
        Console.WriteLine("----------------------------");
    }

    // ---------- 3. SEARCH (category or keyword) ----------
    static void SearchExpense()
    {
        Console.WriteLine("\n--- SEARCH EXPENSE ---");
        Console.WriteLine("1. By Category");
        Console.WriteLine("2. By Keyword (category or description)");
        Console.WriteLine("3. By Amount Range");

        int option = ReadInt("Enter choice: ");
        List<Expense> result;

        if (option == 1)
        {
            string category = ReadCategory();
            result = expenses.Where(e =>
                e.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        else if (option == 2)
        {
            string keyword = ReadRequired("Enter keyword: ");
            result = expenses.Where(e =>
                e.Category.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                e.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        else if (option == 3)
        {
            decimal min = ReadAmount("Minimum amount: ");
            decimal max = ReadAmount("Maximum amount: ");
            result = expenses.Where(e => e.Amount >= min && e.Amount <= max).ToList();
        }
        else
        {
            Console.WriteLine("Invalid choice!");
            return;
        }

        if (result.Count == 0)
        {
            Console.WriteLine("Expense not found!");
            return;
        }

        DisplayList(result);
    }

    // ---------- 4. EDIT ----------
    static void EditExpense()
    {
        Console.WriteLine("\n--- EDIT EXPENSE ---");

        int id = ReadInt("Enter expense ID: ");
        Expense? e = expenses.FirstOrDefault(x => x.Id == id);

        if (e == null)
        {
            Console.WriteLine("Expense ID not found!");
            return;
        }

        Console.WriteLine("\nCurrent Details:");
        DisplayExpense(e);

        Console.WriteLine("\nEnter new details.");
        Console.WriteLine("Press Enter to keep the old value.");

        e.Category = ReadCategory(e.Category);

        Console.Write("New Description [" + e.Description + "]: ");
        string description = Console.ReadLine() ?? "";
        if (!string.IsNullOrWhiteSpace(description))
            e.Description = description.Trim();

        Console.Write("New Amount [" + e.Amount + "]: ");
        string amountInput = Console.ReadLine() ?? "";
        if (!string.IsNullOrWhiteSpace(amountInput))
        {
            if (decimal.TryParse(amountInput, out decimal amount) && amount > 0)
                e.Amount = amount;
            else
                Console.WriteLine("Invalid amount. Old amount retained.");
        }

        Console.Write("New Date (dd-MM-yyyy) [" + e.Date.ToString("dd-MM-yyyy") + "]: ");
        string dateInput = Console.ReadLine() ?? "";
        if (!string.IsNullOrWhiteSpace(dateInput))
        {
            if (TryParseDate(dateInput, out DateTime date))
                e.Date = date;
            else
                Console.WriteLine("Invalid date. Old date retained.");
        }

        Console.WriteLine("\nPayment Mode:");
        for (int i = 0; i < PaymentModes.Length; i++)
            Console.WriteLine((i + 1) + ". " + PaymentModes[i]);
        Console.WriteLine("Press Enter to keep current (" + e.PaymentMode + ").");

        Console.Write("Enter choice: ");
        string payment = Console.ReadLine() ?? "";
        if (int.TryParse(payment, out int p) && p >= 1 && p <= PaymentModes.Length)
            e.PaymentMode = PaymentModes[p - 1];

        SaveExpenses();
        Console.WriteLine("\nExpense updated successfully!");
    }

    // ---------- 5. DELETE ----------
    static void DeleteExpense()
    {
        Console.WriteLine("\n--- DELETE EXPENSE ---");

        int id = ReadInt("Enter expense ID: ");
        Expense? e = expenses.FirstOrDefault(x => x.Id == id);

        if (e == null)
        {
            Console.WriteLine("Expense not found!");
            return;
        }

        DisplayExpense(e);
        Console.Write("Are you sure? (Y/N): ");
        string confirm = Console.ReadLine() ?? "";

        if (confirm.Equals("Y", StringComparison.OrdinalIgnoreCase))
        {
            expenses.Remove(e);
            SaveExpenses();
            Console.WriteLine("Expense deleted successfully!");
        }
        else
        {
            Console.WriteLine("Delete cancelled.");
        }
    }

    // ---------- 6. TOTAL ----------
    static void TotalExpense()
    {
        Console.WriteLine("\n--- TOTAL EXPENSE REPORT ---");

        if (expenses.Count == 0)
        {
            Console.WriteLine("No expenses available.");
            return;
        }

        decimal total = expenses.Sum(e => e.Amount);

        Console.WriteLine("Number of Expenses : " + expenses.Count);
        Console.WriteLine("Total Amount       : Rs. " + total.ToString("N2"));
        Console.WriteLine("Average Expense    : Rs. " + expenses.Average(e => e.Amount).ToString("N2"));

        Expense highest = expenses.OrderByDescending(e => e.Amount).First();
        Expense lowest = expenses.OrderBy(e => e.Amount).First();

        Console.WriteLine("Highest Expense    : Rs. " + highest.Amount.ToString("N2") +
            " (" + highest.Category + " - " + highest.Description + ")");
        Console.WriteLine("Lowest Expense     : Rs. " + lowest.Amount.ToString("N2") +
            " (" + lowest.Category + " - " + lowest.Description + ")");
    }

    // ---------- 7. PAYMENT REPORT ----------
    static void PaymentReport()
    {
        Console.WriteLine("\n--- PAYMENT MODE REPORT ---");

        decimal grand = 0;

        foreach (string mode in PaymentModes)
        {
            decimal sum = expenses.Where(e => e.PaymentMode == mode).Sum(e => e.Amount);
            grand += sum;
            Console.WriteLine("{0,-6}: Rs. {1,12:N2}", mode, sum);
        }

        Console.WriteLine("-----------------------------");
        Console.WriteLine("{0,-6}: Rs. {1,12:N2}", "Total", grand);
    }

    // ---------- 8. CATEGORY SUMMARY ----------
    static void CategorySummary()
    {
        Console.WriteLine("\n--- CATEGORY SUMMARY ---");

        if (expenses.Count == 0)
        {
            Console.WriteLine("No expenses available.");
            return;
        }

        decimal total = expenses.Sum(e => e.Amount);

        var groups = expenses
            .GroupBy(e => e.Category.ToLower())
            .Select(g => new
            {
                Name = g.First().Category,
                Count = g.Count(),
                Sum = g.Sum(x => x.Amount)
            })
            .OrderByDescending(g => g.Sum);

        Console.WriteLine("{0,-18} {1,6} {2,14} {3,8}", "Category", "Count", "Amount (Rs.)", "Share");
        Console.WriteLine(new string('-', 50));

        foreach (var g in groups)
        {
            decimal percent = total == 0 ? 0 : g.Sum * 100 / total;
            Console.WriteLine("{0,-18} {1,6} {2,14:N2} {3,7:N1}%",
                Truncate(g.Name, 18), g.Count, g.Sum, percent);
        }
    }

    // ---------- 9. MONTHLY REPORT ----------
    static void MonthlyReport()
    {
        Console.WriteLine("\n--- MONTHLY REPORT ---");

        if (expenses.Count == 0)
        {
            Console.WriteLine("No expenses available.");
            return;
        }

        var months = expenses
            .GroupBy(e => new { e.Date.Year, e.Date.Month })
            .OrderByDescending(g => g.Key.Year)
            .ThenByDescending(g => g.Key.Month);

        Console.WriteLine("{0,-16} {1,6} {2,14}", "Month", "Count", "Total (Rs.)");
        Console.WriteLine(new string('-', 38));

        foreach (var g in months)
        {
            string name = new DateTime(g.Key.Year, g.Key.Month, 1)
                .ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            Console.WriteLine("{0,-16} {1,6} {2,14:N2}", name, g.Count(), g.Sum(x => x.Amount));
        }
    }

    // ---------- 10. SORT ----------
    static void SortExpenses()
    {
        Console.WriteLine("\n--- SORT EXPENSES ---");
        Console.WriteLine("1. Amount (High to Low)");
        Console.WriteLine("2. Amount (Low to High)");
        Console.WriteLine("3. Date (Newest first)");
        Console.WriteLine("4. Date (Oldest first)");
        Console.WriteLine("5. Category (A-Z)");

        int option = ReadInt("Enter choice: ");
        List<Expense> sorted;

        switch (option)
        {
            case 1: sorted = expenses.OrderByDescending(e => e.Amount).ToList(); break;
            case 2: sorted = expenses.OrderBy(e => e.Amount).ToList(); break;
            case 3: sorted = expenses.OrderByDescending(e => e.Date).ToList(); break;
            case 4: sorted = expenses.OrderBy(e => e.Date).ToList(); break;
            case 5: sorted = expenses.OrderBy(e => e.Category, StringComparer.OrdinalIgnoreCase).ToList(); break;
            default:
                Console.WriteLine("Invalid choice!");
                return;
        }

        DisplayList(sorted);
    }

    // ---------- 11. DATE RANGE FILTER ----------
    static void FilterByDateRange()
    {
        Console.WriteLine("\n--- FILTER BY DATE RANGE ---");

        DateTime from = ReadDate("From date (dd-MM-yyyy): ");
        DateTime to = ReadDate("To date   (dd-MM-yyyy): ");

        if (to < from)
        {
            Console.WriteLine("End date cannot be before start date!");
            return;
        }

        var result = expenses
            .Where(e => e.Date.Date >= from.Date && e.Date.Date <= to.Date)
            .OrderBy(e => e.Date)
            .ToList();

        DisplayList(result);
    }

    // ---------- 12. BUDGET ----------
    static void SetBudget()
    {
        Console.WriteLine("\n--- SET MONTHLY BUDGET ---");
        Console.WriteLine("Current budget: " +
            (monthlyBudget > 0 ? "Rs. " + monthlyBudget.ToString("N2") : "Not set"));

        Console.Write("Enter new budget (0 to remove, Enter to cancel): ");
        string input = Console.ReadLine() ?? "";

        if (string.IsNullOrWhiteSpace(input))
        {
            Console.WriteLine("Cancelled.");
            return;
        }

        if (decimal.TryParse(input, out decimal value) && value >= 0)
        {
            monthlyBudget = value;
            SaveBudget();
            Console.WriteLine(value == 0 ? "Budget removed." : "Budget saved!");
        }
        else
        {
            Console.WriteLine("Invalid amount!");
        }
    }

    static decimal MonthTotal(DateTime date)
    {
        return expenses
            .Where(e => e.Date.Year == date.Year && e.Date.Month == date.Month)
            .Sum(e => e.Amount);
    }

    static void ShowBudgetStatusLine()
    {
        if (monthlyBudget <= 0) return;

        decimal spent = MonthTotal(DateTime.Now);
        decimal remaining = monthlyBudget - spent;

        Console.WriteLine("This month: Rs. " + spent.ToString("N2") +
            " / Rs. " + monthlyBudget.ToString("N2") +
            (remaining >= 0
                ? "  (Left: Rs. " + remaining.ToString("N2") + ")"
                : "  (OVER by Rs. " + (-remaining).ToString("N2") + ")"));
        Console.WriteLine("------------------------------------");
    }

    static void CheckBudgetWarning(DateTime date)
    {
        if (monthlyBudget <= 0) return;

        decimal spent = MonthTotal(date);
        string month = date.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

        if (spent > monthlyBudget)
            Console.WriteLine("WARNING: You have exceeded your budget for " + month +
                " by Rs. " + (spent - monthlyBudget).ToString("N2") + "!");
        else if (spent >= monthlyBudget * 0.8m)
            Console.WriteLine("Heads up: You have used " +
                (spent * 100 / monthlyBudget).ToString("N0") + "% of your " + month + " budget.");
    }

    // ---------- 13. EXPORT CSV ----------
    static void ExportToCsv()
    {
        Console.WriteLine("\n--- EXPORT TO CSV ---");

        if (expenses.Count == 0)
        {
            Console.WriteLine("No expenses to export.");
            return;
        }

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("Id,Date,Category,Description,Amount,PaymentMode");

            foreach (Expense e in expenses.OrderBy(x => x.Date))
            {
                sb.AppendLine(string.Join(",",
                    e.Id,
                    e.Date.ToString("dd-MM-yyyy"),
                    CsvEscape(e.Category),
                    CsvEscape(e.Description),
                    e.Amount.ToString(CultureInfo.InvariantCulture),
                    e.PaymentMode));
            }

            File.WriteAllText(csvPath, sb.ToString());
            Console.WriteLine("Exported " + expenses.Count + " expenses to: " + Path.GetFullPath(csvPath));
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Console.WriteLine("Export failed: " + ex.Message);
        }
    }

    static string CsvEscape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    // ---------- INPUT HELPERS ----------
    static int ReadInt(string message)
    {
        while (true)
        {
            Console.Write(message);

            if (int.TryParse(Console.ReadLine(), out int value))
                return value;

            Console.WriteLine("Please enter a valid number!");
        }
    }

    static string ReadRequired(string message)
    {
        while (true)
        {
            Console.Write(message);
            string value = Console.ReadLine() ?? "";

            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();

            Console.WriteLine("This field cannot be empty!");
        }
    }

    static decimal ReadAmount(string message)
    {
        while (true)
        {
            Console.Write(message);

            if (decimal.TryParse(Console.ReadLine(), out decimal amount) && amount > 0)
                return amount;

            Console.WriteLine("Enter a valid amount greater than zero!");
        }
    }

    static string ReadPaymentMode()
    {
        while (true)
        {
            Console.WriteLine("\nSelect Payment Mode:");
            for (int i = 0; i < PaymentModes.Length; i++)
                Console.WriteLine((i + 1) + ". " + PaymentModes[i]);

            Console.Write("Enter choice: ");

            if (int.TryParse(Console.ReadLine(), out int p) && p >= 1 && p <= PaymentModes.Length)
                return PaymentModes[p - 1];

            Console.WriteLine("Invalid payment mode!");
        }
    }

    // Choose a category from the list.
    // If 'current' is given (edit mode), pressing Enter keeps it.
    static string ReadCategory(string? current = null)
    {
        while (true)
        {
            Console.WriteLine("\nSelect Category:");

            for (int i = 0; i < categories.Count; i++)
                Console.WriteLine((i + 1) + ". " + categories[i]);

            Console.WriteLine((categories.Count + 1) + ". + Add New Category");

            if (current != null)
                Console.WriteLine("Press Enter to keep current (" + current + ").");

            Console.Write("Enter choice: ");
            string input = Console.ReadLine() ?? "";

            if (current != null && string.IsNullOrWhiteSpace(input))
                return current;

            if (int.TryParse(input, out int n))
            {
                if (n >= 1 && n <= categories.Count)
                    return categories[n - 1];

                if (n == categories.Count + 1)
                {
                    string name = ReadRequired("Enter new category name: ");

                    string? existing = categories.FirstOrDefault(c =>
                        c.Equals(name, StringComparison.OrdinalIgnoreCase));

                    if (existing != null)
                        return existing;

                    categories.Add(name);
                    SaveCategories();
                    Console.WriteLine("Category added!");
                    return name;
                }
            }

            Console.WriteLine("Invalid choice!");
        }
    }

    static void SaveCategories()
    {
        try
        {
            File.WriteAllLines(categoriesPath, categories);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Console.WriteLine("Could not save categories: " + ex.Message);
        }
    }

    static void LoadCategories()
    {
        try
        {
            if (File.Exists(categoriesPath))
            {
                var saved = File.ReadAllLines(categoriesPath)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .Select(l => l.Trim())
                    .ToList();

                if (saved.Count > 0)
                    categories = saved;
            }
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            // keep default categories
        }
    }

    static bool TryParseDate(string input, out DateTime date)
    {
        return DateTime.TryParseExact(input.Trim(), "dd-MM-yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    static DateTime ReadDate(string message)
    {
        while (true)
        {
            Console.Write(message);

            if (TryParseDate(Console.ReadLine() ?? "", out DateTime date))
                return date;

            Console.WriteLine("Invalid date! Use format dd-MM-yyyy (e.g. 25-12-2026).");
        }
    }

    static DateTime ReadDateOrToday(string message)
    {
        while (true)
        {
            Console.Write(message);
            string input = Console.ReadLine() ?? "";

            if (string.IsNullOrWhiteSpace(input))
                return DateTime.Now;

            if (TryParseDate(input, out DateTime date))
                return date;

            Console.WriteLine("Invalid date! Use format dd-MM-yyyy (e.g. 25-12-2026).");
        }
    }

    // ---------- FILE HANDLING ----------
    static void SaveExpenses()
    {
        try
        {
            string json = JsonSerializer.Serialize(
                expenses,
                new JsonSerializerOptions { WriteIndented = true });

            File.WriteAllText(filePath, json);
        }
        catch (IOException ex)
        {
            Console.WriteLine("File saving error: " + ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine("Access error: " + ex.Message);
        }
    }

    static void LoadExpenses()
    {
        try
        {
            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath);
                expenses = JsonSerializer.Deserialize<List<Expense>>(json)
                    ?? new List<Expense>();
            }

            if (expenses.Count > 0)
                nextId = expenses.Max(e => e.Id) + 1;
        }
        catch (Exception ex) when (
            ex is IOException ||
            ex is JsonException ||
            ex is UnauthorizedAccessException)
        {
            Console.WriteLine("Unable to load saved data: " + ex.Message);
            expenses = new List<Expense>();
            nextId = 1;
        }
    }

    static void SaveBudget()
    {
        try
        {
            File.WriteAllText(budgetPath, monthlyBudget.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Console.WriteLine("Could not save budget: " + ex.Message);
        }
    }

    static void LoadBudget()
    {
        try
        {
            if (File.Exists(budgetPath) &&
                decimal.TryParse(File.ReadAllText(budgetPath), NumberStyles.Number,
                    CultureInfo.InvariantCulture, out decimal b))
            {
                monthlyBudget = b;
            }
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            monthlyBudget = 0;
        }
    }
}