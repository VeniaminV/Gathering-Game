using System;
using System.Collections.Generic;
using UnityEngine;

public class StoreProduct
{
    public string id, title, desc, price;
    public bool consumable = true;
    public Action grant;
}

// the real-money store catalog. right now every purchase is a free "test" purchase.
// to go live: install Unity IAP 5 (Package Manager > In App Purchasing), create these product ids
// in Google Play / App Store, then replace the body of Purchase() with StoreController.PurchaseProduct(id)
// and call Grant(id) from OnPurchasePending before ConfirmPurchase. (I can wire that up with you.)
public class Store : MonoBehaviour
{
    public readonly List<StoreProduct> products = new List<StoreProduct>();
    public bool TestMode = true;
    GameManager G => GameManager.I;

    void Awake()
    {
        var S = G.S;
        products.Add(new StoreProduct { id = "coins_100", title = "100 gold", desc = "A little handful", price = "$0.99", grant = () => S.coins += 100 });
        products.Add(new StoreProduct { id = "coins_550", title = "550 gold", desc = "Most popular", price = "$4.99", grant = () => S.coins += 550 });
        products.Add(new StoreProduct { id = "coins_1200", title = "1200 gold", desc = "Best value", price = "$9.99", grant = () => S.coins += 1200 });
        products.Add(new StoreProduct
        {
            id = "starter_pack", title = "Starter Pack", desc = "200 gold + 30 Wood & Stone, 15 Scrap & Fiber", price = "$1.99", consumable = false,
            grant = () => { G.SetFlag("starter"); S.coins += 200; G.AddStored(Res.Wood, 30); G.AddStored(Res.Stone, 30); G.AddStored(Res.Scrap, 15); G.AddStored(Res.Fiber, 15); }
        });
        products.Add(new StoreProduct { id = "ad_free", title = "Ad-Free Pass", desc = "Removes forced ads on mobile", price = "$2.99", consumable = false, grant = () => S.adFree = true });
    }

    public StoreProduct Get(string id) => products.Find(p => p.id == id);

    public bool Owned(StoreProduct p) => !p.consumable && (p.id == "ad_free" ? G.S.adFree : G.HasFlag("iap_" + p.id));

    public void Purchase(string id)
    {
        var p = Get(id);
        if (p == null || Owned(p)) return;
        // TODO (go live): StoreController.PurchaseProduct(id); grant happens in the pending callback
        Grant(id);
    }

    public void Grant(string id)
    {
        var p = Get(id);
        if (p == null) return;
        p.grant();
        if (!p.consumable) G.SetFlag("iap_" + p.id);
        G.Save();
        Sfx.Play(Sfx.Coin);
        G.Toast((TestMode ? "Purchased (test): " : "Purchased: ") + p.title);
    }

    // required on iOS once real purchases exist
    public void Restore() { G.Toast(TestMode ? "Nothing to restore in test mode" : "Restoring purchases..."); }
}
