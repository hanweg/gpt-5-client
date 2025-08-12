using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ChatGPT5Client.WPF.ViewModels;

namespace ChatGPT5Client.WPF.Controls;

public partial class LoomVisualizationControl : UserControl
{
    private bool _isPanning;
    private Point _lastMousePosition;
    private Dictionary<Guid, ConversationNode> _nodes = new();
    private List<ConnectionLine> _connections = new();
    
    public LoomVisualizationControl()
    {
        InitializeComponent();
        
        // Setup mouse events for panning
        GraphCanvas.MouseLeftButtonDown += OnCanvasMouseLeftButtonDown;
        GraphCanvas.MouseLeftButtonUp += OnCanvasMouseLeftButtonUp;
        GraphCanvas.MouseMove += OnCanvasMouseMove;
        GraphCanvas.MouseWheel += OnCanvasMouseWheel;
    }
    
    private void OnCanvasMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            // Double-click on a node
            var hitTest = VisualTreeHelper.HitTest(GraphCanvas, e.GetPosition(GraphCanvas));
            if (hitTest != null)
            {
                var element = hitTest.VisualHit;
                while (element != null && element is not ConversationNode)
                {
                    element = VisualTreeHelper.GetParent(element) as DependencyObject;
                }
                
                if (element is ConversationNode node)
                {
                    OnNodeDoubleClick(node);
                    return;
                }
            }
        }
        
        // Start panning
        _isPanning = true;
        _lastMousePosition = e.GetPosition(this);
        GraphCanvas.CaptureMouse();
        e.Handled = true;
    }
    
    private void OnCanvasMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isPanning)
        {
            _isPanning = false;
            GraphCanvas.ReleaseMouseCapture();
            e.Handled = true;
        }
    }
    
    private void OnCanvasMouseMove(object sender, MouseEventArgs e)
    {
        if (_isPanning)
        {
            var currentPosition = e.GetPosition(this);
            var deltaX = currentPosition.X - _lastMousePosition.X;
            var deltaY = currentPosition.Y - _lastMousePosition.Y;
            
            PanTransform.X += deltaX;
            PanTransform.Y += deltaY;
            
            _lastMousePosition = currentPosition;
            e.Handled = true;
        }
    }
    
    private void OnCanvasMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var scaleFactor = e.Delta > 0 ? 1.1 : 0.9;
        ZoomTransform.ScaleX *= scaleFactor;
        ZoomTransform.ScaleY *= scaleFactor;
        e.Handled = true;
    }
    
    private void OnNodeDoubleClick(ConversationNode node)
    {
        if (DataContext is LoomVisualizationViewModel viewModel)
        {
            viewModel.OpenConversationCommand?.Execute(node.ConversationId);
        }
    }
    
    public void UpdateGraph(List<GraphNode> nodes, List<GraphConnection> connections)
    {
        GraphCanvas.Children.Clear();
        _nodes.Clear();
        _connections.Clear();
        
        if (nodes == null || nodes.Count == 0)
            return;
        
        // Calculate positions based on layout type
        var positions = CalculateNodePositions(nodes, connections);
        
        // Draw connections first (so they appear behind nodes)
        foreach (var connection in connections)
        {
            if (positions.TryGetValue(connection.FromId, out var fromPos) &&
                positions.TryGetValue(connection.ToId, out var toPos))
            {
                var line = CreateConnectionLine(fromPos, toPos, connection.Type);
                GraphCanvas.Children.Add(line);
                _connections.Add(line);
            }
        }
        
        // Draw nodes
        foreach (var node in nodes)
        {
            if (positions.TryGetValue(node.Id, out var position))
            {
                var visualNode = CreateNode(node, position);
                GraphCanvas.Children.Add(visualNode);
                _nodes[node.Id] = visualNode;
            }
        }
    }
    
    private Dictionary<Guid, Point> CalculateNodePositions(List<GraphNode> nodes, List<GraphConnection> connections)
    {
        var positions = new Dictionary<Guid, Point>();
        
        // Simple tree layout for now
        var levels = new Dictionary<Guid, int>();
        var levelCounts = new Dictionary<int, int>();
        
        // Find root nodes (nodes without incoming connections)
        var roots = nodes.Where(n => !connections.Any(c => c.ToId == n.Id)).ToList();
        if (!roots.Any() && nodes.Any())
            roots.Add(nodes.First());
        
        // Assign levels using BFS
        var queue = new Queue<(Guid id, int level)>();
        foreach (var root in roots)
        {
            queue.Enqueue((root.Id, 0));
            levels[root.Id] = 0;
        }
        
        while (queue.Count > 0)
        {
            var (nodeId, level) = queue.Dequeue();
            
            var children = connections.Where(c => c.FromId == nodeId).Select(c => c.ToId);
            foreach (var childId in children)
            {
                if (!levels.ContainsKey(childId))
                {
                    levels[childId] = level + 1;
                    queue.Enqueue((childId, level + 1));
                }
            }
        }
        
        // Count nodes at each level
        foreach (var kvp in levels)
        {
            if (!levelCounts.ContainsKey(kvp.Value))
                levelCounts[kvp.Value] = 0;
            levelCounts[kvp.Value]++;
        }
        
        // Calculate positions
        var levelIndices = new Dictionary<int, int>();
        var verticalSpacing = 150;
        var horizontalSpacing = 200;
        
        foreach (var node in nodes)
        {
            if (levels.TryGetValue(node.Id, out var level))
            {
                if (!levelIndices.ContainsKey(level))
                    levelIndices[level] = 0;
                
                var index = levelIndices[level];
                var totalAtLevel = levelCounts[level];
                
                var x = 1000 + (index - totalAtLevel / 2.0) * horizontalSpacing;
                var y = 100 + level * verticalSpacing;
                
                positions[node.Id] = new Point(x, y);
                levelIndices[level]++;
            }
        }
        
        return positions;
    }
    
    private ConversationNode CreateNode(GraphNode node, Point position)
    {
        var visualNode = new ConversationNode
        {
            ConversationId = node.Id,
            UpdatedAt = node.UpdatedAt
        };
        
        visualNode.UpdateData(node.Title, node.TokenCount, node.IsCurrent);
        
        Canvas.SetLeft(visualNode, position.X - 75); // Center the node
        Canvas.SetTop(visualNode, position.Y - 30);
        
        return visualNode;
    }
    
    private ConnectionLine CreateConnectionLine(Point from, Point to, string type)
    {
        var line = new ConnectionLine
        {
            StartPoint = from,
            EndPoint = to,
            ConnectionType = type
        };
        
        return line;
    }
}

// Custom controls for nodes and connections
public class ConversationNode : Border
{
    public Guid ConversationId { get; set; }
    public string Title { get; set; } = "";
    public bool IsCurrent { get; set; }
    public int TokenCount { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    private TextBlock? _titleText;
    private TextBlock? _detailsText;
    
    public ConversationNode()
    {
        Width = 150;
        Height = 60;
        CornerRadius = new CornerRadius(8);
        BorderThickness = new Thickness(2);
        
        Initialize();
    }
    
    private void Initialize()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        
        _titleText = new TextBlock
        {
            Text = Title,
            FontWeight = FontWeights.Bold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(5, 5, 5, 0)
        };
        Grid.SetRow(_titleText, 0);
        
        _detailsText = new TextBlock
        {
            Text = $"{TokenCount} tokens",
            FontSize = 10,
            Opacity = 0.7,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(5, 0, 5, 5)
        };
        Grid.SetRow(_detailsText, 1);
        
        grid.Children.Add(_titleText);
        grid.Children.Add(_detailsText);
        
        Child = grid;
        
        UpdateAppearance();
    }
    
    public void UpdateData(string title, int tokenCount, bool isCurrent)
    {
        Title = title;
        TokenCount = tokenCount;
        IsCurrent = isCurrent;
        
        if (_titleText != null)
            _titleText.Text = title;
        if (_detailsText != null)
            _detailsText.Text = $"{tokenCount} tokens";
            
        UpdateAppearance();
    }
    
    private void UpdateAppearance()
    {
        if (IsCurrent)
        {
            Background = (Brush)Application.Current.Resources["AccentHueLightBrush"] ?? Brushes.LightBlue;
            BorderBrush = (Brush)Application.Current.Resources["AccentHueMidBrush"] ?? Brushes.Blue;
        }
        else
        {
            Background = (Brush)Application.Current.Resources["MaterialDesignCardBackground"] ?? Brushes.White;
            BorderBrush = (Brush)Application.Current.Resources["PrimaryHueMidBrush"] ?? Brushes.Gray;
        }
    }
}

public class ConnectionLine : Shape
{
    public Point StartPoint { get; set; }
    public Point EndPoint { get; set; }
    public string ConnectionType { get; set; } = "fork";
    
    protected override Geometry DefiningGeometry
    {
        get
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(StartPoint, false, false);
                
                // Create a curved line
                var midPoint = new Point(
                    (StartPoint.X + EndPoint.X) / 2,
                    (StartPoint.Y + EndPoint.Y) / 2 + 20
                );
                
                context.QuadraticBezierTo(midPoint, EndPoint, true, false);
            }
            return geometry;
        }
    }
    
    public ConnectionLine()
    {
        StrokeThickness = 2;
        UpdateAppearance();
    }
    
    private void UpdateAppearance()
    {
        if (ConnectionType == "merge")
        {
            Stroke = (Brush)Application.Current.Resources["SecondaryHueMidBrush"] ?? Brushes.Orange;
            StrokeDashArray = new DoubleCollection { 5, 2 };
        }
        else
        {
            Stroke = (Brush)Application.Current.Resources["PrimaryHueDarkBrush"] ?? Brushes.DarkGray;
        }
    }
}

// View model data classes
public class GraphNode
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public bool IsCurrent { get; set; }
    public int TokenCount { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class GraphConnection
{
    public Guid FromId { get; set; }
    public Guid ToId { get; set; }
    public string Type { get; set; } = "fork"; // "fork" or "merge"
}