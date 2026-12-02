namespace LibraryBooks;

internal static class Program
{
    private const string ConnectionString = "Data Source=books.db";

    private static void Main()
    {
        CreateDatabase();

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("1 — добавить 2–3 книги");
            Console.WriteLine("2 — вывести все книги");
            Console.WriteLine("3 — найти по автору");
            Console.WriteLine("4 — изменить цену книги");
            Console.WriteLine("5 — удалить книгу");
            Console.WriteLine("6 — книги в диапазоне цен (бонус)");
            Console.WriteLine("0 — выход");
            Console.Write("Выбор: ");

            var choice = Console.ReadLine();
            switch (choice)
            {
                case "1": SeedBooks(); break;
                case "2": ShowAllBooks(); break;
                case "3": FindByAuthorPrompt(); break;
                case "4": UpdatePricePrompt(); break;
                case "5": DeleteBookPrompt(); break;
                case "6": PriceRangePrompt(); break;
                case "0": return;
                default: Console.WriteLine("Нет такого пункта."); break;
            }
        }
    }

    // ---------- Этап 1: создание таблицы ----------
    private static void CreateDatabase()
    {
        using var connection = new SqliteConnection(ConnectionString);
        try
        {
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText =
                @"CREATE TABLE IF NOT EXISTS Books (
                    Id     INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title  TEXT    NOT NULL,
                    Author TEXT,
                    Year   INTEGER,
                    Price  REAL
                )";
            command.ExecuteNonQuery();
        }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Ошибка при создании таблицы: {ex.Message}");
        }
        // using закрывает соединение сам — эквивалент finally с Close().
    }

    // ---------- Этап 2: методы ----------

    // 1. INSERT. Параметризованный запрос — без склейки строк.
    private static void AddBook(string title, string author, int year, double price)
    {
        using var connection = new SqliteConnection(ConnectionString);
        try
        {
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO Books (Title, Author, Year, Price) VALUES (@title, @author, @year, @price)";
            command.Parameters.AddWithValue("@title", title);
            command.Parameters.AddWithValue("@author", author);
            command.Parameters.AddWithValue("@year", year);
            command.Parameters.AddWithValue("@price", price);
            command.ExecuteNonQuery();
            Console.WriteLine($"Добавлена книга: {title}");
        }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Ошибка добавления: {ex.Message}");
        }
    }

    // 2. SELECT + SqliteDataReader, вывод таблицей.
    private static void ShowAllBooks()
    {
        using var connection = new SqliteConnection(ConnectionString);
        try
        {
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Title, Author, Year, Price FROM Books ORDER BY Id";
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                Console.WriteLine("Библиотека пуста.");
                return;
            }

            Console.WriteLine($"{"Id",-4} {"Название",-30} {"Автор",-20} {"Год",-6} {"Цена",-8}");
            Console.WriteLine(new string('-', 70));
            while (reader.Read())
            {
                Console.WriteLine(
                    $"{reader.GetInt32(0),-4} " +
                    $"{reader.GetString(1),-30} " +
                    $"{reader.GetString(2),-20} " +
                    $"{reader.GetInt32(3),-6} " +
                    $"{reader.GetDouble(4):F2}");
            }
        }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Ошибка чтения: {ex.Message}");
        }
    }

    // 3. поиск по автору.
    private static void FindByAuthor(string author)
    {
        using var connection = new SqliteConnection(ConnectionString);
        try
        {
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Title, Author, Year, Price FROM Books WHERE Author LIKE @author";
            
            command.Parameters.AddWithValue("@author", $"%{author}%");
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                Console.WriteLine($"Книг автора «{author}» не найдено.");
                return;
            }

            Console.WriteLine($"{"Id",-4} {"Название",-30} {"Автор",-20} {"Год",-6} {"Цена",-8}");
            Console.WriteLine(new string('-', 70));
            while (reader.Read())
            {
                Console.WriteLine(
                    $"{reader.GetInt32(0),-4} " +
                    $"{reader.GetString(1),-30} " +
                    $"{reader.GetString(2),-20} " +
                    $"{reader.GetInt32(3),-6} " +
                    $"{reader.GetDouble(4):F2}");
            }
        }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Ошибка поиска: {ex.Message}");
        }
    }

    // 4. Обнова цены по Id.
    private static void UpdatePrice(int id, double newPrice)
    {
        using var connection = new SqliteConnection(ConnectionString);
        try
        {
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = "UPDATE Books SET Price = @price WHERE Id = @id";
            command.Parameters.AddWithValue("@price", newPrice);
            command.Parameters.AddWithValue("@id", id);
            var affected = command.ExecuteNonQuery();
            Console.WriteLine(affected == 0
                ? $"Книги с Id = {id} нет."
                : $"Цена книги {id} изменена на {newPrice:F2}");
        }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Ошибка обновления: {ex.Message}");
        }
    }

    // 5. DELETE по Id.
    private static void DeleteBook(int id)
    {
        using var connection = new SqliteConnection(ConnectionString);
        try
        {
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Books WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);
            var affected = command.ExecuteNonQuery();
            Console.WriteLine(affected == 0
                ? $"Книги с Id = {id} нет."
                : $"Книга {id} удалена.");
        }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Ошибка удаления: {ex.Message}");
        }
    }

    private static void FindByPriceRange(double minPrice, double maxPrice)
    {
        using var connection = new SqliteConnection(ConnectionString);
        try
        {
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText =
                "SELECT Id, Title, Author, Year, Price FROM Books WHERE Price BETWEEN @min AND @max ORDER BY Price";
            command.Parameters.AddWithValue("@min", minPrice);
            command.Parameters.AddWithValue("@max", maxPrice);
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                Console.WriteLine($"В диапазоне {minPrice:F2}–{maxPrice:F2} книг нет.");
                return;
            }

            Console.WriteLine($"{"Id",-4} {"Название",-30} {"Автор",-20} {"Год",-6} {"Цена",-8}");
            Console.WriteLine(new string('-', 70));
            while (reader.Read())
            {
                Console.WriteLine(
                    $"{reader.GetInt32(0),-4} " +
                    $"{reader.GetString(1),-30} " +
                    $"{reader.GetString(2),-20} " +
                    $"{reader.GetInt32(3),-6} " +
                    $"{reader.GetDouble(4):F2}");
            }
        }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Ошибка отчёта: {ex.Message}");
        }
    }

    // ---------- Обёртки для ввода из меню ----------
    private static void SeedBooks()
    {
        // Демо-данные: 3 книги, как требует этап 3.
        AddBook("Война и мир", "Лев Толстой", 1869, 890.0);
        AddBook("Мастер и Маргарита", "Михаил Булгаков", 1967, 620.5);
        AddBook("Преступление и наказание", "Фёдор Достоевский", 1866, 540.0);
    }

    private static void FindByAuthorPrompt()
    {
        Console.Write("Имя автора (или часть): ");
        FindByAuthor(Console.ReadLine() ?? "");
    }

    private static void UpdatePricePrompt()
    {
        Console.Write("Id книги: ");
        if (!int.TryParse(Console.ReadLine(), out var id))
        {
            Console.WriteLine("Id должен быть целым числом.");
            return;
        }
        Console.Write("Новая цена: ");
        if (!double.TryParse(Console.ReadLine(), out var price))
        {
            Console.WriteLine("Цена должна быть числом.");
            return;
        }
        UpdatePrice(id, price);
    }

    private static void DeleteBookPrompt()
    {
        Console.Write("Id книги для удаления: ");
        if (!int.TryParse(Console.ReadLine(), out var id))
        {
            Console.WriteLine("Id должен быть целым числом.");
            return;
        }
        DeleteBook(id);
    }

    private static void PriceRangePrompt()
    {
        Console.Write("Минимальная цена: ");
        if (!double.TryParse(Console.ReadLine(), out var min))
        {
            Console.WriteLine("Должно быть числом.");
            return;
        }
        Console.Write("Максимальная цена: ");
        if (!double.TryParse(Console.ReadLine(), out var max))
        {
            Console.WriteLine("Должно быть числом.");
            return;
        }
        FindByPriceRange(min, max);
    }
}