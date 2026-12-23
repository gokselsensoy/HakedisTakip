namespace WebApi.Demo
{
    public class DemoOptions
    {
        public const string Section = "Demo";

        /// <summary>Açılışta demo firmasını ve (proje yoksa) örnek verisini oluşturur.</summary>
        public bool Enabled { get; set; }

        /// <summary>Demo firmasının verisini her gece 03:00'te SİLİP yeniden oluşturur.</summary>
        public bool NightlyReset { get; set; }

        /// <summary>Demo firmasının verisini açılışta SİLİP yeniden oluşturur; eski sürümden kalan örneği yenilemek için.</summary>
        public bool ResetOnStartup { get; set; }
    }
}
