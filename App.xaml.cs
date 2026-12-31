using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Windows;
using ED_MCN.Services.Cargo;
using ED_MCN.Services.Colonies;
using ED_MCN.Services.Commodities;
using ED_MCN.Services.Game;
using ED_MCN.Services.Journal;
using ED_MCN.Services.Market;
using ED_MCN.Services.Spansh;
using ED_MCN.Services.Ui;
using ED_MCN.ViewModels;
using ED_MCN.Views;

namespace ED_MCN
{
    public partial class App : Application
    {
        private ColonyRegistry? _registry;
        private MainViewModel? _mainViewModel;
        private OverlayViewModel? _overlayViewModel;
        private HttpClient? _http;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var locator = new SavedGamesFileLocator();
            var resolver = new CommodityNameResolver();
            var journal = new JournalService(locator, resolver);
            var market = new MarketService(locator, resolver);
            var cargo = new CargoService(locator, resolver);

            _registry = new ColonyRegistry(journal, market, cargo);

            // Spansh asks third-party tools to identify themselves.
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            _http.DefaultRequestHeaders.UserAgent.Add(
                new ProductInfoHeaderValue("ED-MCN", typeof(App).Assembly.GetName().Version?.ToString(3)));
            _http.DefaultRequestHeaders.UserAgent.Add(
                new ProductInfoHeaderValue("(+https://github.com/ox-dl/ED-MCN)"));

            var commodityNames = new SpanshCommodityNames(_http);
            var spansh = new SpanshService(_http, commodityNames);

            // Fetched while the journal is read, so the first supply search does not wait for it.
            _ = commodityNames.PreloadAsync();

            var uiDispatcher = new WpfUiDispatcher(Dispatcher);

            var selection = new ColonySelection();
            _overlayViewModel = new OverlayViewModel(_registry, selection, uiDispatcher);
            var overlay = new OverlayController(() => new OverlayWindow(_overlayViewModel));

            _mainViewModel = new MainViewModel(
                _registry, selection, uiDispatcher, overlay, locator, spansh, new WpfClipboardService());

            var window = new MainWindow(_mainViewModel);
            MainWindow = window;
            window.Show();

            overlay.Apply(_mainViewModel.OverlayMode);

            // The journal replay reads several megabytes: keep it off the UI thread.
            Task.Run(() => _registry.Start());
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _mainViewModel?.Dispose();
            _overlayViewModel?.Dispose();
            _registry?.Dispose();
            _http?.Dispose();

            base.OnExit(e);
        }
    }
}
