using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChatGPT5Client.Data.Repositories;
using ChatGPT5Client.WPF.Controls;
using Microsoft.Extensions.Logging;

namespace ChatGPT5Client.WPF.ViewModels;

public partial class LoomVisualizationViewModel : ObservableObject
{
    private readonly IConversationRepository _conversationRepository;
    private readonly ILogger<LoomVisualizationViewModel> _logger;
    private readonly MainWindowViewModel _mainViewModel;
    
    [ObservableProperty]
    private bool _isLoading;
    
    [ObservableProperty]
    private bool _hasNoData;
    
    [ObservableProperty]
    private int _layoutTypeIndex = 0;
    
    [ObservableProperty]
    private double _zoomLevel = 1.0;
    
    [ObservableProperty]
    private ObservableCollection<GraphNode> _graphNodes = new();
    
    [ObservableProperty]
    private ObservableCollection<GraphConnection> _graphConnections = new();
    
    private LoomVisualizationControl? _visualizationControl;
    
    public LoomVisualizationViewModel(
        IConversationRepository conversationRepository,
        ILogger<LoomVisualizationViewModel> logger,
        MainWindowViewModel mainViewModel)
    {
        _conversationRepository = conversationRepository;
        _logger = logger;
        _mainViewModel = mainViewModel;
        
        HasNoData = true;
    }
    
    public void SetVisualizationControl(LoomVisualizationControl control)
    {
        _visualizationControl = control;
    }
    
    [RelayCommand]
    private async Task Refresh()
    {
        if (_mainViewModel.CurrentConversation == null)
        {
            HasNoData = true;
            return;
        }
        
        await LoadConversationGraph(_mainViewModel.CurrentConversation.Id);
    }
    
    [RelayCommand]
    private void ZoomIn()
    {
        ZoomLevel = Math.Min(ZoomLevel * 1.2, 5.0);
        UpdateZoom();
    }
    
    [RelayCommand]
    private void ZoomOut()
    {
        ZoomLevel = Math.Max(ZoomLevel * 0.8, 0.2);
        UpdateZoom();
    }
    
    [RelayCommand]
    private void ResetZoom()
    {
        ZoomLevel = 1.0;
        UpdateZoom();
    }
    
    [RelayCommand]
    private async Task OpenConversation(Guid conversationId)
    {
        // Find the conversation in the main view model and load it
        var conversation = _mainViewModel.Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (conversation != null)
        {
            await _mainViewModel.LoadConversationCommand.ExecuteAsync(conversation);
            
            // Switch back to chat tab
            _mainViewModel.SelectedTabIndex = 0;
        }
    }
    
    public async Task LoadConversationGraph(Guid conversationId)
    {
        try
        {
            IsLoading = true;
            HasNoData = false;
            
            _logger.LogInformation($"Loading conversation graph for {conversationId}");
            Console.WriteLine($"LoomVisualizationViewModel: Loading graph for conversation {conversationId}");
            
            // Get the graph data from repository
            var (conversations, merges) = await _conversationRepository.GetConversationGraphAsync(conversationId);
            
            Console.WriteLine($"LoomVisualizationViewModel: Found {conversations?.Count ?? 0} conversations and {merges?.Count ?? 0} merges");
            
            if (conversations == null || !conversations.Any())
            {
                Console.WriteLine("LoomVisualizationViewModel: No conversations found, setting HasNoData = true");
                HasNoData = true;
                return;
            }
            
            // Clear existing data
            GraphNodes.Clear();
            GraphConnections.Clear();
            
            // Create nodes
            var nodes = new List<GraphNode>();
            foreach (var conv in conversations)
            {
                nodes.Add(new GraphNode
                {
                    Id = conv.Id,
                    Title = conv.Title,
                    IsCurrent = conv.Id == conversationId,
                    TokenCount = conv.TotalTokens,
                    UpdatedAt = conv.UpdatedAt
                });
            }
            
            // Create connections for forks
            var connections = new List<GraphConnection>();
            foreach (var conv in conversations.Where(c => c.ParentConversationId.HasValue))
            {
                connections.Add(new GraphConnection
                {
                    FromId = conv.ParentConversationId.Value,
                    ToId = conv.Id,
                    Type = "fork"
                });
            }
            
            // Create connections for merges
            if (merges != null)
            {
                Console.WriteLine($"LoomVisualizationViewModel: Processing {merges.Count} merges");
                foreach (var merge in merges)
                {
                    Console.WriteLine($"  Processing merge: Result={merge.ResultConversationId}");
                    if (merge.Sources != null)
                    {
                        foreach (var source in merge.Sources)
                        {
                            // Only add connection if both nodes exist in our graph
                            if (nodes.Any(n => n.Id == source.SourceConversationId) && 
                                nodes.Any(n => n.Id == merge.ResultConversationId))
                            {
                                connections.Add(new GraphConnection
                                {
                                    FromId = source.SourceConversationId,
                                    ToId = merge.ResultConversationId,
                                    Type = "merge"
                                });
                                Console.WriteLine($"    Added merge connection: {source.SourceConversationId} -> {merge.ResultConversationId}");
                            }
                            else
                            {
                                Console.WriteLine($"    Skipping merge connection: {source.SourceConversationId} -> {merge.ResultConversationId} (nodes not in graph)");
                            }
                        }
                    }
                }
            }
            
            // Update collections
            foreach (var node in nodes)
                GraphNodes.Add(node);
            
            foreach (var connection in connections)
                GraphConnections.Add(connection);
            
            // Update the visualization
            Console.WriteLine($"LoomVisualizationViewModel: Updating visualization with {nodes.Count} nodes and {connections.Count} connections");
            _visualizationControl?.UpdateGraph(nodes, connections);
            
            if (_visualizationControl == null)
            {
                Console.WriteLine("WARNING: _visualizationControl is null!");
            }
            
            _logger.LogInformation($"Loaded {nodes.Count} nodes and {connections.Count} connections");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading conversation graph");
            Console.WriteLine($"LoomVisualizationViewModel error: {ex}");
            HasNoData = true;
        }
        finally
        {
            IsLoading = false;
            Console.WriteLine($"LoomVisualizationViewModel: Loading complete. HasNoData = {HasNoData}");
        }
    }
    
    private void UpdateZoom()
    {
        if (_visualizationControl != null)
        {
            var zoomTransform = _visualizationControl.FindName("ZoomTransform") as System.Windows.Media.ScaleTransform;
            if (zoomTransform != null)
            {
                zoomTransform.ScaleX = ZoomLevel;
                zoomTransform.ScaleY = ZoomLevel;
            }
        }
    }
    
    partial void OnLayoutTypeIndexChanged(int value)
    {
        // Re-layout the graph when layout type changes
        if (_visualizationControl != null && GraphNodes.Any())
        {
            _visualizationControl.UpdateGraph(GraphNodes.ToList(), GraphConnections.ToList());
        }
    }
}