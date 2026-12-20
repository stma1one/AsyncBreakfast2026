using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>מדגימה ביטול שיתופי של הטוסט בלי לעצור את החלב ואת המאפה.</summary>
class Kitchen
{
    /// <summary>מפעילה את הארוחה ומאפשרת לבקש ביטול מהמקלדת.</summary>
    static async Task Main()
    {
        // תוספת שלא הופיעה בסרטון: לחיצה על C בזמן ההכנה שולחת את בקשת הביטול.
        // Main מחזיקה את מקור הביטול; פעולת הארוחה מקבלת רק את הטוקן.
        using CancellationTokenSource source = new CancellationTokenSource();
        bool canReadKeyboard = !Console.IsInputRedirected;
        if (canReadKeyboard)
        {
            ConsoleOutput.WriteLine("Press C while the toast is cooking to cancel the toast only.", ConsoleColor.DarkMagenta);
        }

        Task breakfastTask = NoamBreakfast(source.Token);

        // KeyAvailable בודקת אם יש מקש בלי להיתקע בהמתנה לקלט.
        // ההשהיה הקצרה בין בדיקות לא חוסמת תהליכון ואינה מעכבת את הכנת המנות.
        while (canReadKeyboard && !breakfastTask.IsCompleted && !source.IsCancellationRequested)
        {
            if (Console.KeyAvailable && Console.ReadKey(intercept: true).Key == ConsoleKey.C)
            {
                ConsoleOutput.WriteLine("Cancellation requested for Toast", ConsoleColor.DarkMagenta);
                source.Cancel(); // מבקשת ביטול. רק פעולה שמאזינה לטוקן תוכל להגיב.
            }
            else
            {
                await Task.Delay(50);
            }
        }

        // מחכים לסיום כל ההכנות גם אם ביקשנו לבטל את הטוסט.
        await breakfastTask;
    }

    /// <summary>מעבירה את הטוקן לטוסט בלבד ומטפלת בביטול של הארוחה המלאה.</summary>
    static async Task NoamBreakfast(CancellationToken token)
    {
        Task<Meal> toastTask = new Toast().Make(token); // הטוסט מאזין לבקשת הביטול.
        Task<Meal> milkTask = new Milk().Make();       // החלב ממשיך גם אם ביקשנו לבטל.
        Task<Meal> pastryTask = new Pastry().Make();   // גם המאפה לא מקבל את טוקן הביטול.

        List<Task<Meal>> mealTasks = new List<Task<Meal>>();
        mealTasks.Add(toastTask);
        mealTasks.Add(milkTask);
        mealTasks.Add(pastryTask);

        try
        {
            // גם אם הטוסט מבוטל, WhenAll מחכה עד שגם החלב והמאפה מסיימים.
            Meal[] meals = await Task.WhenAll(mealTasks);
            foreach (Meal meal in meals)
            {
                meal.PutOnPlate();
            }
            ConsoleOutput.WriteLine("breakfast ready", ConsoleColor.DarkGreen);
        }
        catch (OperationCanceledException) when (toastTask.IsCanceled)
        {
            // אין מערך תוצאות כש-WhenAll מבוטלת. שתי המשימות האחרות כבר סיימו בהצלחה.
            Meal milk = await milkTask;
            Meal pastry = await pastryTask;
            milk.PutOnPlate();
            pastry.PutOnPlate();
            ConsoleOutput.WriteLine("Toast canceled. Milk and pastry are ready.", ConsoleColor.DarkMagenta);
        }
    }
}

/// <summary>מחלקת הבסיס עם הנתונים ופעולת ההכנה המשותפים למנות.</summary>
class Meal
{
    /// <summary>שם המנה שיוצג במסוף.</summary>
    public string Name { get; }

    /// <summary>משך ההכנה המדומה, במילישניות.</summary>
    public int PrepMs { get; }

    private bool isReady;
    private readonly ConsoleColor backgroundColor;

    /// <summary>שומרת את שם המנה, את זמן ההכנה ואת צבע התצוגה שלה.</summary>
    public Meal(string name, int prepMs, ConsoleColor backgroundColor)
    {
        Name = name;
        PrepMs = prepMs;
        this.backgroundColor = backgroundColor;
        isReady = false;
    }

    /// <summary>מדמה הכנה. אם לא מקבלים טוקן, הפעולה לא מאזינה לבקשת ביטול.</summary>
    public virtual async Task<Meal> Make(CancellationToken token = default)
    {
        ConsoleOutput.WriteLine(Name + ": start", backgroundColor);

        // אם התבקשה עצירה, ה-await זורק OperationCanceledException.
        // במקרה כזה לא נגיע להודעת הסיום ולא נסמן את המנה כמוכנה.
        await Task.Delay(PrepMs, token);

        ConsoleOutput.WriteLine(Name + ": done", backgroundColor);
        isReady = true;
        return this;
    }

    /// <summary>מדפיסה שהמנה הוגשה רק אחרי שפעולת ההכנה סימנה שהיא מוכנה.</summary>
    public void PutOnPlate()
    {
        if (isReady)
        {
            ConsoleOutput.WriteLine(Name + " on the plate", backgroundColor);
        }
    }
}

/// <summary>מנת טוסט בצבע זהוב, עם שלוש שניות הכנה.</summary>
class Toast : Meal
{
    public Toast() : base("Toast", 3000, ConsoleColor.DarkYellow)
    {
    }
}

/// <summary>מנת חלב בצבע כחול, עם שניית הכנה אחת.</summary>
class Milk : Meal
{
    public Milk() : base("Milk", 1000, ConsoleColor.DarkBlue)
    {
    }
}

/// <summary>מנת מאפה בצבע אדום כהה, עם שתי שניות הכנה.</summary>
class Pastry : Meal
{
    public Pastry() : base("Pastry", 2000, ConsoleColor.DarkRed)
    {
    }
}

/// <summary>מדפיסה שורה בצבע אחד, בלי לערבב צבעים בין פעולות.</summary>
static class ConsoleOutput
{
    private static readonly object ColorLock = new object();

    /// <summary>מחליפה צבע להדפסה אחת ומיד מחזירה את ברירת המחדל.</summary>
    public static void WriteLine(string message, ConsoleColor backgroundColor)
    {
        lock (ColorLock)
        {
            Console.ForegroundColor = backgroundColor == ConsoleColor.DarkYellow ? ConsoleColor.Black : ConsoleColor.White;
            Console.BackgroundColor = backgroundColor;
            Console.WriteLine(message);
            Console.ResetColor();
        }
    }
}
