using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SukiCrush
{
    /// <summary>Sprite, HP bar, dan countdown satu musuh. Collider dipakai untuk memilih target.</summary>
    public class EnemyView : MonoBehaviour
    {
        public Enemy Model { get; private set; }
        SpriteRenderer sprite;
        Bar bar;
        Text info, countdown;
        Image badge, marker;
        RectTransform ui;
        Vector3 home;

        public static EnemyView Create(Enemy e, Transform canvas)
        {
            var go = new GameObject("Enemy " + e.Name);
            var v = go.AddComponent<EnemyView>();
            v.Build(e, canvas);
            return v;
        }

        void Build(Enemy e, Transform canvas)
        {
            Model = e;
            float size = e.IsBoss ? 2.75f : e.Kind == EnemyKind.Elite ? 2.2f : 2f;
            const float ground = 0.75f;
            home = new Vector3(-6.75f + 2.45f * e.Slot, ground + size / 2f, 0);
            transform.position = home;

            sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = Resources.Load<Sprite>("Enemies/" + e.Sprite);
            transform.localScale = Vector3.one * (size / sprite.sprite.bounds.size.y);
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = sprite.sprite.bounds.size;

            // 1 unit dunia = 100 px UI (lihat UIKit).
            ui = (RectTransform)new GameObject("EnemyUI", typeof(RectTransform)).transform;
            ui.SetParent(canvas, false);
            ui.SetAsFirstSibling();
            ui.anchoredPosition = new Vector2(home.x * 100f, ground * 100f);
            marker = UIKit.Image(ui, 0, -57, 236, 108, new Color(1f, 0.8f, 0.25f, 0.3f));
            bar = new Bar(ui, 0, -22, 220, 28, UIKit.Primary, 18);
            info = UIKit.Label(ui, "", 0, -72, 230, 60, 18);
            badge = UIKit.Image(ui, 80, size * 100f - 24, 62, 52, UIKit.Back);
            countdown = UIKit.Label(badge.transform, "", 0, 0, 62, 52, 30, UIKit.Gold, bold: true);
        }

        public void Refresh(bool isTarget)
        {
            bar.Set(Model.Hp, Model.MaxHp);
            string extra = $"ATK {Model.Atk}  DEF {Model.Def}";
            if (Model.Shield > 0) extra += $"  SHD {Model.Shield}";
            if (Model.SmashTimer > 0) extra = $"PENGHANCUR: {Model.SmashTimer} giliran!";
            info.text = Model.Name + "\n" + extra;
            info.color = Model.SmashTimer > 0 ? UIKit.Gold : Color.white;
            countdown.text = Model.Countdown.ToString();
            countdown.color = Model.Countdown <= 1 ? UIKit.Primary : UIKit.Gold;
            marker.enabled = isTarget && Model.Alive;
        }

        public IEnumerator Shake()
        {
            for (float t = 0; t < 0.2f; t += Time.deltaTime)
            {
                transform.position = home + Vector3.right * (Mathf.Sin(t * 70f) * 0.1f);
                yield return null;
            }
            transform.position = home;
        }

        public IEnumerator Lunge()
        {
            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            {
                transform.position = home + Vector3.down * (Mathf.Sin(t / 0.3f * Mathf.PI) * 0.35f);
                yield return null;
            }
            transform.position = home;
        }

        public IEnumerator Die()
        {
            ui.gameObject.SetActive(false);
            GetComponent<Collider2D>().enabled = false;
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                sprite.color = new Color(1, 1, 1, 1 - t / 0.35f);
                yield return null;
            }
            sprite.enabled = false;
        }

        void OnDestroy() { if (ui != null) Destroy(ui.gameObject); }
    }
}
