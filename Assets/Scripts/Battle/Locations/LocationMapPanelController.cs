using System.Collections.Generic;
using AudioSystem;
using Battle;
using UnityEngine;

public class LocationMapPanelController : MonoBehaviour
{
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private LocationFlowController flowController;
    [SerializeField] private List<LocationMapButton> locationNodes = new();
    [SerializeField] private LocationInfoWindow infoWindow;
    [SerializeField] private List<LocationMapPath> paths = new();

    private void Awake()
    {
        if (enemySpawner == null)
            enemySpawner = FindAnyObjectByType<EnemySpawner>();

        if (flowController == null)
            flowController = FindAnyObjectByType<LocationFlowController>();

        CacheLocationNodesIfNeeded();
        BindLocationNodes();

        if (infoWindow != null)
        {
            infoWindow.Initialize(enemySpawner);
            infoWindow.OnEnterRequested += HandleEnterRequested;
            infoWindow.OnCloseRequested += HandleInfoWindowClosed;
            infoWindow.Hide();
        }
    }

    private void OnEnable()
    {
        infoWindow?.Hide();
        Refresh();

        if (enemySpawner != null)
        {
            enemySpawner.OnLocationChanged += Refresh;
            enemySpawner.OnLevelChanged += Refresh;
            enemySpawner.OnWaveCleared += Refresh;
        }
    }

    private void OnDisable()
    {
        if (enemySpawner != null)
        {
            enemySpawner.OnLocationChanged -= Refresh;
            enemySpawner.OnLevelChanged -= Refresh;
            enemySpawner.OnWaveCleared -= Refresh;
        }
    }

    private void OnDestroy()
    {
        if (infoWindow != null)
        {
            infoWindow.OnEnterRequested -= HandleEnterRequested;
            infoWindow.OnCloseRequested -= HandleInfoWindowClosed;
        }
    }

    private void Refresh()
    {
        if (enemySpawner == null)
            return;

        RefreshNodeSelection();
        if (infoWindow != null && infoWindow.IsOpen)
            infoWindow.RefreshContent();
    }

    private void CacheLocationNodesIfNeeded()
    {
        if (locationNodes.Count > 0)
            return;

        GetComponentsInChildren(true, locationNodes);
    }

    private void BindLocationNodes()
    {
        for (int i = 0; i < locationNodes.Count; i++)
        {
            if (locationNodes[i] == null)
                continue;

            locationNodes[i].Bind(HandleLocationSelected);
        }
    }

    private void RefreshNodeSelection()
    {
        for (int i = 0; i < locationNodes.Count; i++)
        {
            LocationMapButton node = locationNodes[i];
            if (node == null)
                continue;

            bool isUnlocked = enemySpawner == null ||
                              node.Location == null ||
                              enemySpawner.IsLocationUnlocked(node.Location);
            bool isCompleted = enemySpawner != null &&
                               node.Location != null &&
                               enemySpawner.IsLocationCompleted(node.Location);
            node.SetMapState(isUnlocked, isCompleted);
        }
        foreach (var path in paths) if (path != null) path.RefreshState();
    }

    private void HandleLocationSelected(LocationMapButton locationButton)
    {
        if (locationButton == null || locationButton.Location == null)
            return;

        LocationDefinition location = locationButton.Location;
        if (enemySpawner != null && enemySpawner.IsLocationUnlocked(location) == false)
        {
            infoWindow?.Hide();
            RefreshNodeSelection();
            return;
        }

        if (flowController != null)
            flowController.SelectLocation(location.LocationId);
        else if (enemySpawner != null)
            enemySpawner.SelectLocation(location.LocationId, false);

        if (infoWindow != null)
        {
            UiAudio.Play(infoWindow.DisplayedLocation != null ? UiAudio.Select : UiAudio.Open);
            infoWindow.Show(location, locationButton.RectTransform);
        }
        RefreshNodeSelection();
    }

    private void HandleEnterRequested(LocationDefinition location)
    {
        if (location == null)
            return;

        if (enemySpawner != null && enemySpawner.IsLocationUnlocked(location) == false)
        {
            infoWindow?.Hide();
            RefreshNodeSelection();
            return;
        }

        if (flowController != null)
        {
            if (flowController.SelectLocation(location.LocationId) == false)
            {
                infoWindow?.Hide();
                RefreshNodeSelection();
                return;
            }

            infoWindow?.Hide();
            flowController.EnterSelectedLocation();
            UiAudio.Play(UiAudio.Click);
            return;
        }

        if (enemySpawner != null)
        {
            if (enemySpawner.SelectLocation(location.LocationId, false) == false)
            {
                infoWindow?.Hide();
                RefreshNodeSelection();
                return;
            }

            infoWindow?.Hide();
            enemySpawner.EnterBattle();
            UiAudio.Play(UiAudio.Click);
        }
    }

    private void HandleInfoWindowClosed()
    {
        if (infoWindow != null && infoWindow.DisplayedLocation != null) UiAudio.Play(UiAudio.Close);
        infoWindow?.Hide();
    }
}
