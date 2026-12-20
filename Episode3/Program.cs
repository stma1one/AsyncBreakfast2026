using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>מדגימה שתי דרכים לחכות לאותן פעולות הכנה.</summary>
class Kitchen
{
    /// <summary>בלי ארגומנטים מריצים את שתי ההדגמות; אפשר לבחור any או all.</summary>
    static async Task Main(string[] args)
    {
        if (args.Length == 0 || args[0] == "any")
        {
            ConsoleOutput.WriteLine("=== WhenAny: plate each dish as it finishes ===", ConsoleColor.DarkMagenta);
            await NoamBreakfast(useWhenAny: true);
        }

        if (args.Length == 0 || args[0] == "all")
        {
            ConsoleOutput.WriteLine("=== WhenAll: plate after all dishes finish ===", ConsoleColor.DarkMagenta);
            await NoamBreakfast(useWhenAny: false);
        }

        if (args.Length > 0 && args[0] != "any" && args[0] != "all")
        {
            Console.WriteLine("Use any or all, or run without arguments to see both.");
        }
    }

    /// <summary>מכינה את ארוחת הבוקר של נועם ומגישה לפי שיטת ההמתנה שנבחרה.</summary>
    static async Task NoamBreakfast(bool useWhenAny)
    {
        // מתחילים את שלוש פעולות ההכנה לפני שמחכים לאחת מהן.
        Task<Meal> toastTask = new Toast().Make();
        Task<Meal> milkTask = new Milk().Make();
        Task<Meal> pastryTask = new Pastry().Make();

        // הרשימה שומרת הפניות למשימות שכבר התחילו. היא לא מפעילה אותן.
        List<Task<Meal>> mealTasks = new List<Task<Meal>>();
        mealTasks.Add(toastTask);
        mealTasks.Add(milkTask);
        mealTasks.Add(pastryTask);

        if (useWhenAny)
        {
            while (mealTasks.Count > 0)
            {
                // ה-await הראשון מחזיר משימה שסיימה, לא את המנה עצמה.
                Task<Meal> finishedTask = await Task.WhenAny(mealTasks);
                mealTasks.Remove(finishedTask); // לא נחכה שוב למשימה שכבר הסתיימה.
                Meal meal = await finishedTask; // ה-await השני מחזיר את המנה.
                meal.PutOnPlate();
            }
        }
        else
        {
            // מחכים לכולן. סדר המנות במערך הוא סדר ההכנסה לרשימה, לא סדר הסיום.
            Meal[] meals = await Task.WhenAll(mealTasks);
            foreach (Meal meal in meals)
            {
                meal.PutOnPlate();
            }
        }

        ConsoleOutput.WriteLine("breakfast ready", ConsoleColor.DarkGreen);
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

    /// <summary>מדמה הכנה בלי לחסום את התהליכון ומחזירה את אותה מנה כשהיא מוכנה.</summary>
    public virtual async Task<Meal> Make()
    {
        ConsoleOutput.WriteLine(Name + ": start", backgroundColor);
        await Task.Delay(PrepMs);
        ConsoleOutput.WriteLine(Name + ": done", backgroundColor);
        isReady = true;
        return this; // אותה מנה שעליה קראנו ל-Make, לא אובייקט חדש.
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
        // צבע המסוף משותף, לכן רק פעולה אחת משנה צבע וכותבת בכל פעם.
        lock (ColorLock)
        {
            Console.ForegroundColor = backgroundColor == ConsoleColor.DarkYellow ? ConsoleColor.Black : ConsoleColor.White;
            Console.BackgroundColor = backgroundColor;
            Console.WriteLine(message);
            Console.ResetColor();
        }
    }
}
