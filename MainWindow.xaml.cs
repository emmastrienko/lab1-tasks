using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lab1_Tasks
{
    public partial class MainWindow : Window
    {
        private const int N = 5;
        private const int IntervalStep = 500;
        private const int MinInterval = 500;
        private const int MaxInterval = 1500;

        private readonly List<PanelState> _panels = new();
        private readonly CancellationTokenSource _cts = new();

        public MainWindow()
        {
            InitializeComponent();
            BuildPanels();
            StartAllTasks();
        }

        private void BuildPanels()
        {
            RootGrid.ColumnDefinitions.Clear();
            RootGrid.Children.Clear();
            _panels.Clear();

            for (int i = 0; i < N; i++)
            {
                RootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var border = new Border
                {
                    Background = Brushes.Gray,
                    Margin = new Thickness(2),
                    Cursor = Cursors.Hand
                };

                var label = new TextBlock
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    TextAlignment = TextAlignment.Center,
                    IsHitTestVisible = false // Текст не буде перехоплювати клік
                };

                border.Child = label;
                Grid.SetColumn(border, i);
                RootGrid.Children.Add(border);

                int intervalMs = Random.Shared.Next(MinInterval, MaxInterval + 1);

                var state = new PanelState
                {
                    Index = i,
                    Border = border,
                    Label = label,
                    IntervalMs = intervalMs
                };

                var captured = state;
                border.PreviewMouseLeftButtonDown += (_, _) => OnPanelClicked(captured);

                _panels.Add(state);
            }
        }

        private void StartAllTasks()
        {
            foreach (var panel in _panels)
            {
                var captured = panel;
                Task.Run(() => PanelLoop(captured, _cts.Token), _cts.Token);
            }
        }

        private async Task PanelLoop(PanelState state, CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    // Читаємо затримку для очікування
                    int delay = Volatile.Read(ref state.IntervalMs);
                    await Task.Delay(delay, ct).ConfigureAwait(false);

                    var color = RandomColor();

                    await Dispatcher.InvokeAsync(() =>
                    {
                        // ВАЖЛИВО: Читаємо актуальне значення знову, 
                        // щоб не затерти зміни від кліку старим значенням delay
                        int currentInterval = Volatile.Read(ref state.IntervalMs);
                        state.Border.Background = new SolidColorBrush(color);
                        state.Label.Text = $"Task {state.Index + 1}\nInterval: {currentInterval} ms";
                    });
                }
            }
            catch (OperationCanceledException)
            {
                // Коректне завершення: виняток скасування виникає при закритті вікна.
                System.Diagnostics.Debug.WriteLine($"Потік для панелі {state.Index + 1} успішно завершив роботу.");
            }
        }

        private void OnPanelClicked(PanelState state)
        {
            // Збільшуємо інтервал (стає ПІВ СЕКУНДИ повільніше за 1 клік)
            int currentInterval = Interlocked.Add(ref state.IntervalMs, IntervalStep);
            
            // Миттєво оновлюємо текст, щоб користувач бачив зміни цифр ОДРАЗУ
            state.Label.Text = $"Task {state.Index + 1}\nInterval: {currentInterval} ms";
            
            // Візуальний відгук: на мить міняємо колір тексту
            state.Label.Foreground = Brushes.Yellow;
            Task.Delay(150).ContinueWith(_ => 
                Dispatcher.InvokeAsync(() => state.Label.Foreground = Brushes.White));
        }

        private Color RandomColor()
        {
            return Color.FromRgb(
                (byte)Random.Shared.Next(256),
                (byte)Random.Shared.Next(256),
                (byte)Random.Shared.Next(256));
        }

        protected override void OnClosed(EventArgs e)
        {
            _cts.Cancel();
            base.OnClosed(e);
        }
    }

    internal class PanelState
    {
        public int Index;
        public Border Border = null!;
        public TextBlock Label = null!;
        public int IntervalMs;
    }
}