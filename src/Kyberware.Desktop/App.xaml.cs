namespace Kyberware.Desktop;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new MainPage()) { Title = "Kyberware" };

		// Vlastný horný panel v štýle Claude appky — značkové logo + wordmark vľavo, pozadie
		// splýva s canvasom obsahu (light/dark podľa systému, zladené s wwwroot/app.css).
		// Renderuje sa aj v unpackaged builde (WindowsPackageType=None); ikonu na taskbare
		// určuje samostatne ikona .exe (<ApplicationIcon> v csproj), nie tento panel.
		var titleBar = new TitleBar
		{
			Title = "Kyberware",
			Icon = "titlebar_logo.png",
			HeightRequest = 48,
		};
		titleBar.SetAppThemeColor(TitleBar.BackgroundColorProperty, ThemeColor("KwCanvasLight"), ThemeColor("KwCanvasDark"));
		titleBar.SetAppThemeColor(TitleBar.ForegroundColorProperty, ThemeColor("KwInkLight"), ThemeColor("KwInkDark"));
		window.TitleBar = titleBar;

		return window;
	}

	/// <summary>Farebný token z App.xaml resources (jediný zdroj palety pre natívnu vrstvu).</summary>
	private Color ThemeColor(string key) => (Color)Resources[key];
}
