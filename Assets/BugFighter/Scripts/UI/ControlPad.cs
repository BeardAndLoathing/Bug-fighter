using TMPro;
using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Bottom-of-screen controls: weak/strong punch and kick, hold-to-block, three move cards
    /// and the gesture zone. Movement is automatic, so there is no stick.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ControlPad : MonoBehaviour
    {
        static readonly Color PanelColor = new Color(0.1f, 0.12f, 0.11f, 1f);
        static readonly Color ZoneColor = new Color(0.17f, 0.21f, 0.19f, 1f);
        static readonly Color PunchColor = new Color(0.85f, 0.45f, 0.2f, 1f);
        static readonly Color KickColor = new Color(0.25f, 0.55f, 0.8f, 1f);
        static readonly Color BlockColor = new Color(0.45f, 0.5f, 0.55f, 1f);
        static readonly Color CardColor = new Color(0.24f, 0.3f, 0.27f, 1f);
        static readonly Color CardSelectedColor = new Color(0.42f, 0.55f, 0.3f, 1f);
        static readonly Color SuperReadyColor = new Color(0.75f, 0.3f, 0.75f, 1f);

        Fighter player;
        GestureZone zone;
        readonly PressButton[] cards = new PressButton[3];
        readonly MoveData[] cardMoves = new MoveData[3];
        int selectedCard = -1;
        bool superReadyShown;

        public void Build(Transform canvas, float split)
        {
            RectTransform root = (RectTransform)transform;
            root.SetParent(canvas, false);
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(1f, split);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.Panel("Background", root, PanelColor, 0f, 0f, 1f, 1f, true);

            for (int i = 0; i < 3; i++)
            {
                float x0 = 0.03f + i * 0.193f;
                PressButton card = UIFactory.Button("MoveCard" + i, root, "", CardColor, x0, 0.8f, x0 + 0.183f, 0.97f, 28f);
                int index = i;
                card.Click = () => SelectCard(index);
                cards[i] = card;
            }

            zone = UIFactory.Panel("GestureZone", root, ZoneColor, 0.03f, 0.04f, 0.599f, 0.77f, true).gameObject.AddComponent<GestureZone>();
            zone.Build();
            zone.ShapeTraced = OnShapeTraced;

            AddAttack(root, "PUNCH\nweak", PunchColor * 0.85f, 0.635f, 0.68f, 0.795f, 0.97f, FighterCommand.PunchLight);
            AddAttack(root, "PUNCH\nstrong", PunchColor, 0.81f, 0.68f, 0.97f, 0.97f, FighterCommand.PunchHeavy);
            AddAttack(root, "KICK\nweak", KickColor * 0.85f, 0.635f, 0.36f, 0.795f, 0.65f, FighterCommand.KickLight);
            AddAttack(root, "KICK\nstrong", KickColor, 0.81f, 0.36f, 0.97f, 0.65f, FighterCommand.KickHeavy);

            PressButton block = UIFactory.Button("Block", root, "BLOCK\nhold", BlockColor, 0.635f, 0.04f, 0.97f, 0.33f, 44f);
            block.Down = () => SetBlock(true);
            block.Up = () => SetBlock(false);
        }

        void AddAttack(Transform root, string text, Color color, float minX, float minY, float maxX, float maxY, FighterCommand command)
        {
            color.a = 1f;
            PressButton button = UIFactory.Button(text, root, text, color, minX, minY, maxX, maxY, 34f);
            button.Down = () => Send(command);
        }

        public void Bind(Fighter fighter)
        {
            player = fighter;
            BugData data = fighter.Data;
            cardMoves[0] = data.specialA;
            cardMoves[1] = data.specialB;
            cardMoves[2] = data.super;
            for (int i = 0; i < 3; i++)
            {
                MoveData move = cardMoves[i];
                cards[i].Label.text = move == null ? "-" : move.displayName + "\n<size=70%>" + GestureLibrary.GetName(move.gesture) + "</size>";
            }
            zone.SetShapes(ShapeOf(0), ShapeOf(1), ShapeOf(2));
            superReadyShown = false;
            selectedCard = -1;
            SelectCard(0);
        }

        GestureShape ShapeOf(int card)
        {
            return cardMoves[card] == null ? GestureShape.None : cardMoves[card].gesture;
        }

        void SelectCard(int index)
        {
            selectedCard = index;
            for (int i = 0; i < 3; i++)
            {
                cards[i].SetColor(CardBaseColor(i));
            }
            zone.ShowGuide(ShapeOf(index));
        }

        Color CardBaseColor(int index)
        {
            if (index == selectedCard) return CardSelectedColor;
            if (index == 2 && superReadyShown) return SuperReadyColor;
            return CardColor;
        }

        void Send(FighterCommand command)
        {
            if (player != null) player.BufferCommand(command);
        }

        void SetBlock(bool held)
        {
            if (player != null) player.SetBlockHeld(held);
        }

        void OnShapeTraced(GestureShape shape)
        {
            if (player == null) return;
            if (shape == GestureShape.None)
            {
                zone.ShowFeedback("Try again", new Color(1f, 0.6f, 0.5f));
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                MoveData move = cardMoves[i];
                if (move == null || move.gesture != shape) continue;
                if (move.meterCost > player.Meter)
                {
                    zone.ShowFeedback("Need full venom", new Color(0.9f, 0.6f, 1f));
                    return;
                }
                player.BufferCommand(i == 0 ? FighterCommand.SpecialA : (i == 1 ? FighterCommand.SpecialB : FighterCommand.Super));
                zone.ShowFeedback(move.displayName, new Color(0.6f, 1f, 0.7f));
                return;
            }
        }

        void Update()
        {
            if (player == null || cardMoves[2] == null) return;
            bool ready = player.Meter >= cardMoves[2].meterCost;
            if (ready != superReadyShown)
            {
                superReadyShown = ready;
                cards[2].SetColor(CardBaseColor(2));
            }
        }
    }
}
