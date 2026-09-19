# Sky Isles — 浮遊島の群島

雲海の上に浮かぶ島々を飛び回るドローン配送ステージ。
現行の `1-1`（平面グリッドの街）とは逆に、**高さ方向**が主役のステージになっている。

制作元はプロジェクト直下の `claude_mati.blend`、Blenderのアクティブシーンは `SKY_ISLES`。

## ステージの構成

段丘状の崖をもつ浮遊島 **24個**（上面は着地できる平坦な草地、高さ 14〜46m）。
雲デッキ 1枚（290×290m、高さ約0m）。

| 分類 | 内容 |
| --- | --- |
| 障害物 | 石のリングゲート10、岩塔11（当たるとダメージ） |
| 通路 | 手すり付き吊り橋9、発着パッド9、石畳の道46、階段10、柵56 |
| 施設 | 東屋1、小屋10、貨物クレーン5、噴水3、池6、石畳広場7 |
| 装飾物 | 遺跡アーチ6、オベリスク16、旗23、灯籠45、樽10、木箱7、岩30 |
| 緑化 | 樹木35、茂み75 |
| 空中・雲 | 滝37、浮遊岩片80、クリスタル24、雲塊45 |
| 運搬物 | 42個（後述） |

MeshRenderer 683個、48,724三角形。マテリアル16種（すべてBuilt-in Standard）。

雲デッキは見た目だけの飾りではなく、**落下した荷物の受け皿**として機能する。
浮遊島ステージは島の隙間が空いているため、これがないと荷物が落ち続けて回収できない。

## 導入用アセット

- `SkyIsles_Stage.prefab`：Collider・タグ・Staticを設定済み。**これを使うのを推奨。**
- `SkyIsles.fbx`：編集元からのモデル。126個のGoalSocketを含む。
- `Materials/`：Built-inレンダーパイプライン用のStandardマテリアル。

現在開いていた `Assets/Scenes/1-1.unity` のオブジェクトやコンポーネントは**変更していない**。
Prefabはステージ形状の導入用で、ゲーム進行・UI・プレイヤーを含む完成シーンではない。

## 位置・縮尺

Prefabルートを **位置 (714.5, 0, 88.5) / 回転 (0, 0, 0) / Scale (1, 1, 1)** に置く。
回転補正は不要（Blender側で吸収済み）。内部の `Stage_SkyIsles` の回転は維持すること。

Blenderでは1単位=1m。Blenderの(x, y, z)はUnityの(x, z, y)に対応する。

- `PlayerSpawn` のUnityワールド座標 = **(662.8511, 17.5426, 42.8509)**
  既存プレイヤー開始位置と一致することをUnity MCPで検証済み。
- ステージ全体のワールド範囲 = 中心(714.5, 88.5)、**約290×290m**、最高点 Y=57.00m
- 島の上面の高さ = Y 14〜46m、雲デッキ = Y 約0m

> **注意**：このステージは既存の街（`mati` / `mic` / `moritenpure` など）と同じワールド座標を占める。
> 併用はできないので、使うときは街側のオブジェクトを非アクティブにするか、別シーンに配置すること。

## 既存コンポーネントとの対応

命名の接頭辞がそのまま設定ルールになっている。

| 接頭辞 | 準備済み | 用途 |
| --- | --- | --- |
| `SAFE_Isle_*` | 非Convex MeshCollider、`safe`タグ、Static | 島本体。着地面 |
| `SAFE_CloudDeck` | 非Convex MeshCollider、`safe`タグ、Static | 落下した荷物の受け皿 |
| `SAFE_Pad_*` | 同上 | 発着パッド。`SAFE_Pad_Start`が開始地点 |
| `SAFE_Bridge_*` | 同上 | 島をつなぐ手すり付き吊り橋 |
| `SAFE_Prop_*` | 同上（359個） | 小屋・東屋・広場・階段・柵・噴水・池・道・旗・灯籠・樽・箱・岩・樹木・遺跡・クレーン |
| `OBSTACLE_Gate_*` / `OBSTACLE_Spire_*` | 非Convex MeshCollider、Untagged、Static | 当たるとダメージ（21個） |
| `DECOR_*` | **Colliderなし**、Static | 滝・浮遊岩片・クリスタル・雲塊・茂み（261個）。すり抜ける |
| `GoalSocket_000`〜`125` | 126個の空オブジェクト | 既存Goalを番号順に配置 |
| `CARGO__move_to_scene_root` | 運搬物42個。ルートにBoxCollider、カテゴリタグ、Static解除済み | 既存`TestLuggega`を設定 |
| `RecoveryVolume` | BoxCollider Size=(300,4,300)、Is Trigger、`resporn`付与済み | 雲デッキの下の最終受け皿 |

`safe`タグの有無がそのままダメージ判定になる。
`PlayerConllermix` は `safe` / `Luggage` / `Tama` / `Goal` 以外との衝突でダメージを与えるため、
**着地・接触しても問題ない物はすべて`safe`**、**当ててダメージを出したい物だけUntagged**にしてある。
茂みや滝などのすり抜けてほしい物にはColliderを付けていない。

## ゴールの引き継ぎ

既存`Goals`配下の126個のGoalを再利用し、`GoalSocket_000`〜`125`のワールド位置へ順番に移せば、
既存のUI・音・Particle・`goalring`参照をそのまま保持できる。

新規に判定を作る場合は、各Socketの中心で **4×0.12×4m** のBoxCollider。
Socketは接地面より0.06m高い位置にあるので、この寸法で判定の下面と床がほぼ一致する。

`GoalConller`は **OnCollisionStay** を使うため、ゴールの **Is Triggerはfalse**。
Goalタグは`Goal`。`Nokori1`、`smartphone`、`goalring`、`goalpariticle`の参照を維持すること。
`Goalrandam.Goals`と`Carryinformation.Goals`は同じ番号順の126要素を使用する。

Socketは島の草地・石畳広場・発着パッド・雲デッキ上に分散。小物との干渉を避けて配置してある。

## 運搬物

42個：`Smallthings`の木箱16個、`Tree`の針葉樹18本、`Bigthings`の石柱8個。
`Luggage`カテゴリは既存の`Luggagecreate`と既存Luggageプレハブを再利用する想定。

同じ見た目の樹木・木箱・岩が`SAFE_Prop_*`にもあるが、そちらは**背景用で持ち上げられない**。
運搬できるのは `CARGO__move_to_scene_root` の中の42個だけ。

`PlayerConllermix` は `collision.transform.parent == null` を条件にしているため、
**プレイ開始前に `CARGO__move_to_scene_root` の中身をワールド座標を保ったままシーンルートへ移す**こと。
Staticにはしない（Prefab側で解除済み）。

既存`TestLuggega`の`Boom`、`honboomhani`などの参照は各自で引き継ぐ。
同スクリプトはStart時に不足するRigidbodyとLineRendererを追加し、Colliderの体積から重量とHPを計算する。

## 既存コードの固定条件への対応

Unity MCPで確認した現行コードの固定条件と、本ステージでの対応：

- `Goalrandam`：ゴール数126固定ループ → **GoalSocketをちょうど126個**用意した。
- `Luggagecreate` / `resporn` / `GoalConller`：荷物の出現・再出現が
  **X=637〜792、Y=63、Z=23〜154** に固定 → この範囲の**全面が雲デッキと島の上**に載るよう配置した。
  範囲内40×40=1600点からY=63で真下にレイを飛ばし、**1600/1600が接地**することを確認済み。
- ステージ最高点は Y=57.00m。荷物の出現高度 Y=63 より低いので、荷物が地形に埋まって出現することはない。
- `PlayerConllermix`：一部のリスポーンが既存親オブジェクト基準のlocalPositionを使う → プレイヤーの親構造は変更していない。
- `GoalConller`など：`1-1` / `1-1Player2` のシーン名分岐がある。
- `PlayerConllermix.Restart()`：`1-1`を直接ロードする。

別名の新しいシーンとして公開する場合は、シーン名分岐とリトライ遷移先の調整が別途必要。

## 再書き出し

Blenderファイル内のTextデータ `SkyIsles_Generate.py` に、今回の生成処理をすべて保存してある。
Blenderのテキストエディタから実行すると同じステージが再生成される（乱数シード固定）。

小物の配置は「占有リスト方式」で、島ごとに
中央施設 → 道 → 滝 → 柵 → 大型構造物 → 灯籠・旗 → 緑化 → 小物 → 運搬物 → ゴール
の順に、先に置いた物の半径を避けながら詰めている。
ゴール位置は最後にレイキャストで実際の表面へスナップさせている。

FBX出力設定：Forward=-Z、Up=Y、Apply Unit=true、Apply Scalings=FBX Units Scale、
Apply Transform=false、Animation=false。カメラ・ライトは出力しない。

生成スクリプト末尾で、ステージ全体をZ軸まわりに180°回してからFBXに出している。
Blender→FBX→Unityの変換が (x, y, z) → (-x, z, -y) になるため、これで
Unity側の回転補正が不要になり、Prefabは位置を置くだけで済む。この処理は消さないこと。

形状や配置を編集した後は、GoalSocketの接地・上方クリアランスを再確認すること。

## 検証結果

Unity上でPrefabを実際に配置し、物理レイキャストで検査した結果。

- GoalSocket 126個：上方3.5mの障害物 **0件**、接地なし **0件**、接地面との隙間 最大0.186m
- 荷物落下範囲の接地率 **1600/1600**
- `PlayerSpawn` = (662.8511, 17.5426, 42.8509)、`SAFE_Pad_Start` の0.79m上
- MeshCollider 380個、BoxCollider 44個、運搬物42個（全てStatic解除）
- MeshRenderer 683個、48,724三角形、**欠落・エラーShaderマテリアル 0件**
- Blender側でも、空中装飾（クリスタル・浮遊岩片・雲塊）が島と交差していないことを
  円柱判定で確認済み（交差 **0件**）。小物の浮き（接地なし）も **0件**
- Unity ConsoleのError 0件

Play Modeでのゲーム進行テストは未実施。
