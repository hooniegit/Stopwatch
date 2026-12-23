namespace StopwatchApp.Tests;

/// <summary>WPF 객체를 만드는 테스트를 STA 스레드에서 실행한다.</summary>
internal static class Sta
{
    public static T Run<T>(Func<T> action)
    {
        T result = default!;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { result = action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null) throw new InvalidOperationException("STA 작업 실패", error);
        return result;
    }
}
