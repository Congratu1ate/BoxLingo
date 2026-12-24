using BoxLingo.App;
using BoxLingo.Config;

namespace BoxLingo;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // 单实例：避免重复注册全局快捷键
        using var mutex = new Mutex(initiallyOwned: true, name: "BoxLingo_SingleInstance_2D9B1A7E", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show("框译（BoxLingo）已在运行。", "框译", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var config = ConfigStore.Load(ConfigStore.DefaultPath);
        Application.Run(new TrayApplicationContext(config));
    }
}
