using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BugFighter
{
    /// <summary>Bug select screen and the win/lose overlay.</summary>
    [DisallowMultipleComponent]
    public sealed class MenuView : MonoBehaviour
    {
        static readonly Color Backdrop = new Color(0.08f, 0.11f, 0.09f, 1f);
        static readonly Color TileColor = new Color(0.2f, 0.27f, 0.23f, 1f);
        static readonly Color TileSelected = new Color(0.42f, 0.55f, 0.3f, 1f);
        static readonly Color TileLocked = new Color(0.16f, 0.17f, 0.17f, 1f);
        static readonly Color GoColor = new Color(0.85f, 0.45f, 0.2f, 1f);

        public Action<BugData> FightRequested;
        public Action RematchRequested;
        public Action ChangeBugRequested;

        RosterData roster;
        GameObject selectPanel;
        GameObject resultPanel;
        PressButton[] tiles;
        TextMeshProUGUI detail;
        TextMeshProUGUI winsLabel;
        TextMeshProUGUI resultTitle;
        TextMeshProUGUI resultNote;
        PressButton fightButton;
        int selected = -1;

        public void Build(Transform canvas, RosterData rosterData)
        {
            roster = rosterData;
            RectTransform root = (RectTransform)transform;
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            BuildSelect(root);
            BuildResult(root);
            resultPanel.SetActive(false);
        }

        void BuildSelect(Transform root)
        {
            Image panel = UIFactory.Panel("Select", root, Backdrop, 0f, 0f, 1f, 1f, true);
            selectPanel = panel.gameObject;
            Transform p = panel.transform;

            UIFactory.Label("Title", p, "BUG FIGHTER", 120f, new Color(1f, 0.85f, 0.3f), 0.06f, 0.88f, 0.94f, 0.96f, TextAlignmentOptions.Center);
            winsLabel = UIFactory.Label("Wins", p, "", 34f, new Color(1f, 1f, 1f, 0.7f), 0.06f, 0.85f, 0.94f, 0.88f, TextAlignmentOptions.Center);

            int count = roster.bugs.Length;
            int rows = Mathf.Max(1, (count + 1) / 2);
            float top = 0.84f;
            float bottom = 0.33f;
            float rowHeight = (top - bottom) / rows;
            tiles = new PressButton[count];
            for (int i = 0; i < count; i++)
            {
                int column = i % 2;
                int row = i / 2;
                float x0 = column == 0 ? 0.05f : 0.51f;
                float y1 = top - row * rowHeight;
                PressButton tile = UIFactory.Button("Tile" + i, p, "", TileColor, x0, y1 - rowHeight + 0.008f, x0 + 0.44f, y1, 40f);
                int index = i;
                tile.Click = () => Select(index);
                tiles[i] = tile;
            }

            detail = UIFactory.Label("Detail", p, "", 34f, Color.white, 0.06f, 0.15f, 0.94f, 0.32f, TextAlignmentOptions.TopLeft);
            fightButton = UIFactory.Button("Fight", p, "FIGHT", GoColor, 0.2f, 0.04f, 0.8f, 0.13f, 70f);
            fightButton.Click = OnFightClicked;
        }

        void BuildResult(Transform root)
        {
            Image panel = UIFactory.Panel("Result", root, new Color(0f, 0f, 0f, 0.72f), 0f, 0f, 1f, 1f, true);
            resultPanel = panel.gameObject;
            Transform p = panel.transform;
            resultTitle = UIFactory.Label("Title", p, "", 140f, Color.white, 0.08f, 0.62f, 0.92f, 0.76f, TextAlignmentOptions.Center);
            resultNote = UIFactory.Label("Note", p, "", 40f, new Color(1f, 1f, 1f, 0.8f), 0.08f, 0.54f, 0.92f, 0.61f, TextAlignmentOptions.Center);
            PressButton rematch = UIFactory.Button("Rematch", p, "REMATCH", GoColor, 0.2f, 0.4f, 0.8f, 0.49f, 60f);
            rematch.Click = () =>
            {
                resultPanel.SetActive(false);
                if (RematchRequested != null) RematchRequested();
            };
            PressButton change = UIFactory.Button("Change", p, "CHANGE BUG", TileColor, 0.2f, 0.29f, 0.8f, 0.38f, 60f);
            change.Click = () =>
            {
                if (ChangeBugRequested != null) ChangeBugRequested();
            };
        }

        public void ShowSelect()
        {
            resultPanel.SetActive(false);
            selectPanel.SetActive(true);
            int wins = Progress.Wins;
            winsLabel.text = "Wins: " + wins;

            int firstUnlocked = -1;
            for (int i = 0; i < tiles.Length; i++)
            {
                BugData bug = roster.bugs[i];
                bool unlocked = Progress.IsUnlocked(bug);
                if (unlocked && firstUnlocked < 0) firstUnlocked = i;
                string title = bug.specialClass ? bug.displayName + " *" : bug.displayName;
                tiles[i].Label.text = unlocked
                    ? title + "\n<size=60%>" + bug.tagline + "</size>"
                    : title + "\n<size=60%>Locked: " + bug.unlockWins + " wins</size>";
            }
            if (selected < 0 || !Progress.IsUnlocked(roster.bugs[selected])) selected = firstUnlocked;
            Select(selected);
        }

        public void ShowResult(bool playerWon)
        {
            selectPanel.SetActive(false);
            resultPanel.SetActive(true);
            resultTitle.text = playerWon ? "YOU WIN" : "YOU LOSE";
            resultTitle.color = playerWon ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.5f, 0.45f);
            resultNote.text = "Total wins: " + Progress.Wins;
        }

        public void HideAll()
        {
            selectPanel.SetActive(false);
            resultPanel.SetActive(false);
        }

        void Select(int index)
        {
            if (index < 0 || index >= tiles.Length) return;
            BugData bug = roster.bugs[index];
            bool unlocked = Progress.IsUnlocked(bug);
            if (unlocked) selected = index;

            for (int i = 0; i < tiles.Length; i++)
            {
                bool tileUnlocked = Progress.IsUnlocked(roster.bugs[i]);
                tiles[i].SetColor(i == selected ? TileSelected : (tileUnlocked ? TileColor : TileLocked));
            }

            string header = bug.displayName + (bug.specialClass ? "  (special class)" : "") + "  -  " + bug.tagline;
            if (!unlocked)
            {
                detail.text = header + "\nLocked. Win " + bug.unlockWins + " fights to unlock (you have " + Progress.Wins + ").";
                return;
            }
            detail.text = header
                + "\nHealth " + bug.maxHealth + "   Speed " + bug.walkSpeed.ToString("0.0") + "   Range " + bug.preferredRange.ToString("0.0")
                + "\n" + MoveLine(bug.specialA) + "\n" + MoveLine(bug.specialB) + "\n" + MoveLine(bug.super) + "  (full venom)";
        }

        static string MoveLine(MoveData move)
        {
            return move == null ? "-" : move.displayName + ": " + GestureLibrary.GetName(move.gesture);
        }

        void OnFightClicked()
        {
            if (selected < 0) return;
            BugData bug = roster.bugs[selected];
            if (!Progress.IsUnlocked(bug)) return;
            if (FightRequested != null) FightRequested(bug);
        }
    }
}
