using System;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Bluepuls_Authoring_Tool.Views
{
    /// <summary>
    /// TabControl that preserves visited tab visual trees in a hidden panel so switching tabs
    /// never destroys or re-builds heavy DataGrids on every click.
    /// </summary>
    [TemplatePart(Name = "PART_ItemsHolder", Type = typeof(Panel))]
    public class PersistentTabControl : TabControl
    {
        private Panel? _itemsHolder;

        public PersistentTabControl()
        {
            ItemContainerGenerator.StatusChanged += ItemContainerGenerator_StatusChanged;
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _itemsHolder = GetTemplateChild("PART_ItemsHolder") as Panel;
            UpdateSelectedTabContent();
        }

        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            if (ReferenceEquals(e.OriginalSource, this))
                UpdateSelectedTabContent();
        }

        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            if (_itemsHolder == null) return;

            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                _itemsHolder.Children.Clear();
            }
            else if (e.OldItems != null)
            {
                foreach (var oldItem in e.OldItems)
                {
                    var cp = FindChildContentPresenter(oldItem);
                    if (cp != null) _itemsHolder.Children.Remove(cp);
                }
            }

            UpdateSelectedTabContent();
        }

        private void ItemContainerGenerator_StatusChanged(object? sender, EventArgs e)
        {
            if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
            {
                ItemContainerGenerator.StatusChanged -= ItemContainerGenerator_StatusChanged;
                UpdateSelectedTabContent();
            }
        }

        private void UpdateSelectedTabContent()
        {
            if (_itemsHolder == null) return;

            var selectedTab = GetSelectedTabItem();
            if (selectedTab != null)
                EnsureChildContentPresenter(selectedTab);

            foreach (UIElement child in _itemsHolder.Children)
            {
                if (child is ContentPresenter cp)
                {
                    bool isActive = cp.Tag is TabItem ti && ti.IsSelected;
                    cp.Visibility = isActive ? Visibility.Visible : Visibility.Collapsed;
                }
            }
        }

        private TabItem? GetSelectedTabItem()
        {
            if (SelectedItem is TabItem directTab) return directTab;
            if (SelectedItem != null)
                return ItemContainerGenerator.ContainerFromItem(SelectedItem) as TabItem;
            return null;
        }

        private void EnsureChildContentPresenter(TabItem tabItem)
        {
            if (_itemsHolder == null) return;
            var existing = FindChildContentPresenter(tabItem);
            if (existing != null) return;

            var cp = new ContentPresenter
            {
                Content = tabItem.Content,
                ContentTemplate = ContentTemplate,
                ContentTemplateSelector = ContentTemplateSelector,
                ContentStringFormat = ContentStringFormat,
                Visibility = Visibility.Collapsed,
                Tag = tabItem
            };
            _itemsHolder.Children.Add(cp);
        }

        private ContentPresenter? FindChildContentPresenter(object? item)
        {
            if (_itemsHolder == null || item == null) return null;
            foreach (UIElement child in _itemsHolder.Children)
            {
                if (child is ContentPresenter cp && (ReferenceEquals(cp.Tag, item) || ReferenceEquals(cp.Content, item)))
                    return cp;
            }
            return null;
        }
    }
}
