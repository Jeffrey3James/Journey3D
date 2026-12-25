using System.Collections.Generic;
using System.Text;
using GameCore;
using GameModel;
using Quests;
using UnityEngine;

namespace GameUnity {
  /// <summary>
  /// A bare-bones on-screen view (IMGUI, no prefabs needed): quest tracker, toast, interact prompt,
  /// dialogue box with choices, and the stove menu. Replace with your own UI whenever you like;
  /// everything it shows comes from the engine's public state and events.
  /// </summary>
  public sealed class EngineHud : MonoBehaviour {
    public Camera cam;

    string toast;
    float toastUntil;
    bool craftOpen;
    bool shopOpen;
    Vector2 shopScroll;
    bool subscribed;

    void Update () {
      var e = EngineBootstrap.Engine;
      if(e == null) return;
      if(subscribed) {
        bool padBack = (craftOpen || shopOpen) && GamepadInput.Back;
        if(padBack) GamepadInput.ClaimBack();
        if(padBack || Input.GetKeyDown(KeyCode.Escape)) {
          if(craftOpen) CloseMenus(e);
          else if(shopOpen) { e.CloseShop(); CloseMenus(e); }
        }
        return;
      }
      subscribed = true;
      if(cam == null) cam = Camera.main;
      e.Toast += delegate ( string m ) { toast = m; toastUntil = Time.time + 6f; };
      e.UiRequested += delegate ( Interactions.UiPanel panel )
      {
        if(panel == Interactions.UiPanel.Craft && !GameUnity.Ui.UiBootstrap.Owns(GameCore.Ui.UiPanelIds.Craft)) { craftOpen = true; OpenMenu(e); }   // the UI Toolkit screen owns it when it is set up
        if(panel == Interactions.UiPanel.Shop && !GameUnity.Ui.UiBootstrap.Owns(GameCore.Ui.UiPanelIds.Shop)) { shopOpen = true; shopScroll = Vector2.zero; OpenMenu(e); }
      };
    }

    void OnGUI () {
      var e = EngineBootstrap.Engine;
      if(e == null) return;
      if(e.CutsceneActive) return;   // the cutscene UI has the screen

      float s = Mathf.Max(1f, Screen.height / 540f);
      GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
      float w = Screen.width / s, h = Screen.height / s;

      if(!GameUnity.Ui.UiBootstrap.HudOwned) {   // otherwise the UI Toolkit HUD (Hud.uxml) draws all of this
        GUI.Label(new Rect(8, 8, w * 0.5f, 160), Tracker(e));

        string canister = e.ActiveCanisterSummary();
        if(canister != null && !e.Conversation.Active) GUI.Label(new Rect(8, h - 30, 360, 22), canister);

        var t = e.Interactions.Target;
        if(t != null && !e.Conversation.Active && !craftOpen && !shopOpen && cam != null) {
          Vector3 sp = cam.WorldToScreenPoint(new Vector3(t.X, t.Y, 0f));
          string who = string.IsNullOrEmpty(t.DisplayName) ? t.Kind.ToString() : t.DisplayName;
          string label = who + (e.Interactions.IsAvailable(t) ? "" : " (not yet)");
          GUI.Box(new Rect(sp.x / s - 50, (Screen.height - sp.y) / s - 70, 100, 22), label);
        }

        if(Time.time < toastUntil && !string.IsNullOrEmpty(toast))
          GUI.Box(new Rect(w * 0.5f - 240, h - 46, 480, 34), toast);

        if(e.Conversation.Active && e.Conversation.Current != null) DrawDialogue(e, w, h);
      }

      if(craftOpen) DrawCraft(e, w, h);
      if(shopOpen) DrawShop(e, w, h);
    }

    static string Tracker ( GameEngine e ) {
      var sb = new StringBuilder();
      string head = null;
      foreach(var n in e.Quests.ActiveLeaves()) {
        var chore = n;
        while(chore.Parent != null && chore.Parent.Parent != null) chore = chore.Parent;
        if(head == null) { head = chore.Def.Title; sb.AppendLine(head); }

        sb.Append("- ").Append(n.Def.Title);
        if(n.Target > 1) sb.Append(" (").Append(n.Progress).Append("/").Append(n.Target).Append(")");
        if(n.Def.Condition != null && n.Def.Condition.Type == TutorialEvents.Draw)
          sb.Append("   draw: ").Append(n.Def.Condition.Key);
        sb.AppendLine();
      }
      foreach(var c in e.Quests.Choices()) sb.Append("- ").Append(c.Def.Title).AppendLine(" (pick one)");
      return sb.ToString();
    }

    void DrawDialogue ( GameEngine e, float w, float h ) {
      var node = e.Conversation.Current;
      var choices = e.Conversation.VisibleChoices;
      float bh = 96 + choices.Count * 28;
      var r = new Rect(w * 0.5f - 260, h - bh - 12, 520, bh);
      GUI.Box(r, GUIContent.none);
      GUI.Label(new Rect(r.x + 12, r.y + 6, r.width - 24, 22), node.Speaker.Name);
      GUI.Label(new Rect(r.x + 12, r.y + 30, r.width - 24, 60), node.Text);

      if(choices.Count == 0) {
        if(GUI.Button(r, GUIContent.none, GUIStyle.none)) e.Conversation.Advance();
        GUI.Label(new Rect(r.xMax - 130, r.yMax - 22, 120, 20), "tap to continue");
      } else {
        for(int i = 0; i < choices.Count; i++) {
          if(GUI.Button(new Rect(r.x + 12, r.y + 76 + i * 28, r.width - 24, 24), choices[i].Text)) {
            e.Conversation.Choose(i);
            break;
          }
        }
      }
    }

    void DrawShop ( GameEngine e, float w, float h ) {
      var shop = e.ActiveShop;
      if(shop == null) { CloseMenus(e); return; }

      // Snapshots, because buying and selling change the stock and the bag while we draw.
      var buy = new List<string>(shop.StockIds);
      var sell = new List<KeyValuePair<Item, int>>();
      foreach(var kv in e.Facts.Items)
        if(kv.Value > 0 && shop.WillBuy(kv.Key.Id)) sell.Add(kv);

      float contentH = (buy.Count + sell.Count + 2) * 28;
      float bh = Mathf.Min(h - 40, 96 + contentH);
      var r = new Rect(w * 0.5f - 230, h * 0.5f - bh * 0.5f, 460, bh);
      GUI.Box(r, shop.Name);
      GUI.Label(new Rect(r.x + 12, r.y + 24, r.width - 24, 20), "Gold: " + e.Inventory.Gold);

      var view = new Rect(r.x + 8, r.y + 48, r.width - 16, r.height - 48 - 34);
      shopScroll = GUI.BeginScrollView(view, shopScroll, new Rect(0, 0, view.width - 20, contentH));
      float rowW = view.width - 28;
      float y = 0;

      GUI.Label(new Rect(4, y, rowW, 22), "Buy");
      y += 28;
      for(int i = 0; i < buy.Count; i++) {
        string id = buy[i];
        var def = e.ItemDb.Get(id);
        int price = shop.GetBuyPrice(id);
        int stock = shop.GetStock(id);
        string label = (def != null ? def.Name : id) + "   " + price + "g" + (stock == int.MaxValue ? "" : "   x" + stock);
        GUI.enabled = e.Inventory.Gold >= price;
        if(GUI.Button(new Rect(4, y, rowW, 24), label)) e.Buy(id, 1);
        GUI.enabled = true;
        y += 28;
      }

      GUI.Label(new Rect(4, y, rowW, 22), "Sell");
      y += 28;
      for(int i = 0; i < sell.Count; i++) {
        var item = sell[i].Key;
        string label = item.Name + " x" + sell[i].Value + "   " + shop.GetSellPrice(item.Id) + "g each";
        if(GUI.Button(new Rect(4, y, rowW, 24), label)) e.Sell(item.Id, 1);
        y += 28;
      }
      GUI.EndScrollView();

      if(GUI.Button(new Rect(r.x + 12, r.yMax - 28, r.width - 24, 22), "Close")) {
        e.CloseShop();
        CloseMenus(e);
      }
    }

    void DrawCraft ( GameEngine e, float w, float h ) {
      float bh = 84 + e.Recipes.Count * 30;
      var r = new Rect(w * 0.5f - 190, h * 0.5f - bh * 0.5f, 380, bh);
      GUI.Box(r, "Stove");

      var bag = new StringBuilder("Bag: ");
      foreach(var kv in e.Facts.Items) if(kv.Value > 0) bag.Append(kv.Key).Append(' ').Append(kv.Value).Append("  ");
      GUI.Label(new Rect(r.x + 12, r.y + 24, r.width - 24, 20), bag.ToString());

      for(int i = 0; i < e.Recipes.Count; i++) {
        var rec = e.Recipes[i];
        var needs = new StringBuilder();
        foreach(var kv in rec.Needs) needs.Append(kv.Value).Append(' ').Append(kv.Key).Append(' ');
        GUI.enabled = e.CanCraft(rec.Id);
        if(GUI.Button(new Rect(r.x + 12, r.y + 48 + i * 30, r.width - 24, 26), rec.Name + "   (" + needs.ToString().Trim() + ")"))
          e.Craft(rec.Id);
        GUI.enabled = true;
      }

      if(GUI.Button(new Rect(r.x + 12, r.yMax - 28, r.width - 24, 22), "Close")) {
        CloseMenus(e);
      }
    }

    void OpenMenu ( GameEngine e ) {
      e.UiBlocking = true;
      PlayerInputSource3D.MenuOpen = true;
      if(FindObjectOfType<PlayerInputSource3D>() != null) PlayerInputSource3D.ApplyCursor(false);   // free and show the mouse
    }

    void CloseMenus ( GameEngine e ) {
      craftOpen = false;
      shopOpen = false;
      e.UiBlocking = false;
      PlayerInputSource3D.MenuOpen = false;
      var src = FindObjectOfType<PlayerInputSource3D>();   // only lock the mouse in 3D scenes
      if(src != null && src.lockCursor) PlayerInputSource3D.ApplyCursor(true);   // back to mouse look
    }
  }
}