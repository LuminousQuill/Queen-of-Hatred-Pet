using System;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Markup;

namespace MagicGirlLove
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if(args.Length==1 && args[0]=="--mcp")
            {
                return;
            }
            bool first;
            const string instance=@"Local\MagicGirlLoveWpf";
            using(var mutex=new Mutex(true,instance,out first))
            {
                if(!first) return;
                var app=new Application {ShutdownMode=ShutdownMode.OnMainWindowClose};
                using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("Panel.xaml"))
                    app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(resource));
                app.Run(new PetWindow());
            }
        }
    }
}
