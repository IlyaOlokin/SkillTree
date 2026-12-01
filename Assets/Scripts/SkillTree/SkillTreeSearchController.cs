using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

namespace SkillTree
{
    public class SkillTreeSearchController : MonoBehaviour
    {
        private sealed class SearchEntry
        {
            public Node Node;
            public string SearchText;
        }

        [Inject] private MainSkillTree _skillTree;
        [Inject] private SkillTreeNodeHighlightService _highlightService;

        [Header("Search bar")]
        [SerializeField] private TMP_InputField searchInputField;
        [SerializeField] private TMP_Text matchCounter;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button clearButton;
        [SerializeField] private SkillTreeCameraController treeCamera;

        [Header("Search")]
        [SerializeField] private float debounceSeconds = 0.1f;
        [SerializeField] private int searchNodesPerFrame = 128;

        private readonly List<SearchEntry> _entries = new();
        private readonly Dictionary<Node, SearchEntry> _entriesByNode = new();
        private readonly List<string> _terms = new();
        private List<Node> _textMatches;
        private List<Node> _matches = new();
        private int _currentIndex;
        private Coroutine _search;
        private bool _started;
        private bool _focusWhenReady;

        private void Start()
        {
            _started = true;
            EnableSearch();
        }

        private void OnEnable()
        {
            if (_started)
                EnableSearch();
        }

        private void EnableSearch()
        {
            RebuildIndex();
            _skillTree.OnAnyNodeChanged += RefreshNodeIndex;
            _skillTree.OnNodeVisibilityChanged += RefreshVisibleMatches;
            searchInputField.onValueChanged.AddListener(HandleSearchTextChanged);
            searchInputField.onSubmit.AddListener(SubmitSearch);
            previousButton.onClick.AddListener(PreviousMatch);
            nextButton.onClick.AddListener(NextMatch);
            clearButton.onClick.AddListener(ClearQuery);
            HandleSearchTextChanged(searchInputField.text);
        }

        private void OnDisable()
        {
            if (!_started)
                return;

            _skillTree.OnAnyNodeChanged -= RefreshNodeIndex;
            _skillTree.OnNodeVisibilityChanged -= RefreshVisibleMatches;
            searchInputField.onValueChanged.RemoveListener(HandleSearchTextChanged);
            searchInputField.onSubmit.RemoveListener(SubmitSearch);
            previousButton.onClick.RemoveListener(PreviousMatch);
            nextButton.onClick.RemoveListener(NextMatch);
            clearButton.onClick.RemoveListener(ClearQuery);
            CancelSearch();
            if (treeCamera != null)
                treeCamera.CancelFocus();
            _highlightService.ClearHighlights(SkillTreeNodeHighlightLayer.Search);
        }

        private void Update()
        {
            bool find = Input.GetKeyDown(KeyCode.F) &&
                (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if ((!find && !enter) || !searchInputField.isActiveAndEnabled ||
                !searchInputField.IsInteractable() || !searchInputField.textComponent.canvas.isActiveAndEnabled)
                return;

            if (find)
            {
                FocusInput();
                searchInputField.selectionStringAnchorPosition = 0;
                searchInputField.selectionStringFocusPosition = searchInputField.text.Length;
            }
            else if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                FocusCurrentMatch();
            }
        }

        private void FocusInput()
        {
            searchInputField.Select();
            searchInputField.ActivateInputField();
        }

        private void ClearQuery()
        {
            searchInputField.text = string.Empty;
            FocusInput();
        }

        private void SubmitSearch(string query)
        {
            FocusCurrentMatch();
            searchInputField.ActivateInputField();
        }

        private void PreviousMatch() => StepMatch(-1);
        private void NextMatch() => StepMatch(1);

        private void StepMatch(int direction)
        {
            if (_matches.Count == 0)
                return;

            _currentIndex = (_currentIndex + direction + _matches.Count) % _matches.Count;
            UpdateCounter();
            FocusCurrentMatch();
            FocusInput();
        }

        private void FocusCurrentMatch()
        {
            if (_matches.Count > 0 && _matches[_currentIndex] != null)
                treeCamera.TryFocusOn(_matches[_currentIndex].transform.position);
        }

        private void HandleSearchTextChanged(string query)
        {
            CancelSearch();
            treeCamera.CancelFocus();
            _textMatches = null;
            _matches.Clear();
            _currentIndex = 0;
            _highlightService.ClearHighlights(SkillTreeNodeHighlightLayer.Search);
            ParseTerms(query, _terms);
            _focusWhenReady = _terms.Count > 0;
            clearButton.gameObject.SetActive(query.Length > 0);
            ShowResults(false);
            if (_terms.Count > 0)
                _search = StartCoroutine(SearchRoutine());
        }

        private void CancelSearch()
        {
            if (_search == null)
                return;

            StopCoroutine(_search);
            _search = null;
        }

        private IEnumerator SearchRoutine()
        {
            if (debounceSeconds > 0f)
                yield return new WaitForSecondsRealtime(debounceSeconds);

            List<Node> matches = new();
            for (int i = 0; i < _entries.Count; i++)
            {
                SearchEntry entry = _entries[i];
                if (entry.Node != null && IsMatch(entry.SearchText, _terms))
                    matches.Add(entry.Node);

                if (searchNodesPerFrame > 0 && (i + 1) % searchNodesPerFrame == 0)
                    yield return null;
            }

            _textMatches = matches;
            RefreshVisibleMatches();
            if (_focusWhenReady)
                FocusCurrentMatch();
            _focusWhenReady = false;
            _search = null;
        }

        private void RefreshVisibleMatches()
        {
            if (_textMatches == null)
                return;

            List<Node> visible = _textMatches.FindAll(_skillTree.IsNodeVisible);
            if (!_matches.SequenceEqual(visible))
            {
                Node previous = _matches.Count > 0 ? _matches[_currentIndex] : null;
                int retainedIndex = previous != null ? visible.IndexOf(previous) : -1;
                if (previous != null && retainedIndex < 0)
                    treeCamera.CancelFocus();

                _matches = visible;
                _currentIndex = Mathf.Max(0, retainedIndex);
                _highlightService.SetHighlights(SkillTreeNodeHighlightLayer.Search, _matches);
            }
            ShowResults(true);
        }

        private void ShowResults(bool ready)
        {
            matchCounter.gameObject.SetActive(ready);
            bool showArrows = ready && _matches.Count > 0;
            previousButton.gameObject.SetActive(showArrows);
            nextButton.gameObject.SetActive(showArrows);
            if (ready)
                UpdateCounter();
        }

        private void UpdateCounter()
        {
            int position = _matches.Count > 0 ? _currentIndex + 1 : 0;
            matchCounter.text = $"{position}/{_matches.Count}";
        }

        private void RebuildIndex()
        {
            _entries.Clear();
            _entriesByNode.Clear();

            if (_skillTree == null)
                return;

            foreach (Node node in _skillTree.EnumerateNodes())
            {
                if (node == null)
                    continue;

                SearchEntry entry = new SearchEntry
                {
                    Node = node,
                    SearchText = BuildNodeSearchText(node)
                };
                _entries.Add(entry);
                _entriesByNode[node] = entry;
            }
        }

        private void RefreshNodeIndex(Node node)
        {
            if (node == null)
                return;

            if (!_entriesByNode.TryGetValue(node, out SearchEntry entry))
            {
                entry = new SearchEntry { Node = node };
                _entries.Add(entry);
                _entriesByNode[node] = entry;
            }

            bool wasMatch = _terms.Count > 0 && IsMatch(entry.SearchText, _terms);
            entry.SearchText = BuildNodeSearchText(node);

            if (_terms.Count > 0 && wasMatch != IsMatch(entry.SearchText, _terms))
            {
                CancelSearch();
                _search = StartCoroutine(SearchRoutine());
            }
        }

        private static string BuildNodeSearchText(Node node)
        {
            StringBuilder builder = new StringBuilder(256);

            if (node.ShouldShowTooltipTitle())
                AppendSearchText(builder, node.GetTooltipTitle());

            IReadOnlyList<string> descriptions = node.GetTooltipDescriptions();
            if (descriptions != null)
            {
                for (int i = 0; i < descriptions.Count; i++)
                    AppendSearchText(builder, descriptions[i]);
            }

            return NormalizeForSearch(builder.ToString());
        }

        private static void AppendSearchText(StringBuilder builder, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            if (builder.Length > 0)
                builder.Append('\n');

            builder.Append(text);
        }

        private static void ParseTerms(string query, List<string> terms)
        {
            terms.Clear();

            if (string.IsNullOrWhiteSpace(query))
                return;

            string[] rawTerms = query.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < rawTerms.Length; i++)
            {
                string term = NormalizeForSearch(rawTerms[i]);
                if (!string.IsNullOrWhiteSpace(term) && !terms.Contains(term))
                    terms.Add(term);
            }
        }

        private static bool IsMatch(string searchText, IReadOnlyList<string> terms)
        {
            if (string.IsNullOrEmpty(searchText))
                return false;

            for (int i = 0; i < terms.Count; i++)
            {
                if (searchText.IndexOf(terms[i], StringComparison.Ordinal) < 0)
                    return false;
            }

            return true;
        }

        private static string NormalizeForSearch(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            StringBuilder builder = new StringBuilder(text.Length);
            bool insideTag = false;

            for (int i = 0; i < text.Length; i++)
            {
                char character = text[i];
                if (character == '<')
                {
                    insideTag = true;
                    continue;
                }

                if (character == '>')
                {
                    insideTag = false;
                    continue;
                }

                if (!insideTag)
                    builder.Append(char.ToLowerInvariant(character));
            }

            return builder.ToString().Trim();
        }
    }
}
