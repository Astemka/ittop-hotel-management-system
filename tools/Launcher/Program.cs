using System.Diagnostics;

namespace IttopHotel.Run;

internal static class Program
{
    private static int Main(string[] args)
    {
        string? repoRoot = FindRepoRoot(AppContext.BaseDirectory) ?? FindRepoRoot(Directory.GetCurrentDirectory());
        if (repoRoot is null)
        {
            Console.Error.WriteLine("Не удалось найти корень репозитория (IttopHotel.sln).");
            return 1;
        }

        string webProject = Path.Combine(repoRoot, "src", "IttopHotel.Web", "IttopHotel.Web.csproj");
        if (!File.Exists(webProject))
        {
            Console.Error.WriteLine($"Не найден проект веб-приложения: {webProject}");
            return 1;
        }

        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            WorkingDirectory = repoRoot
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(webProject);
        if (args.Length > 0)
        {
            startInfo.ArgumentList.Add("--");
            foreach (string arg in args)
            {
                startInfo.ArgumentList.Add(arg);
            }
        }

        using Process? process = Process.Start(startInfo);
        if (process is null)
        {
            Console.Error.WriteLine("Не удалось запустить веб-приложение.");
            return 1;
        }

        ConsoleCancelEventHandler cancelHandler = (_, e) =>
        {
            if (!process.HasExited)
            {
                e.Cancel = true;
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                }
            }
        };

        Console.CancelKeyPress += cancelHandler;
        try
        {
            process.WaitForExit();
            return process.ExitCode;
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
        }
    }

    private static string? FindRepoRoot(string startPath)
    {
        DirectoryInfo? directory = new(Path.GetFullPath(startPath));
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "IttopHotel.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
