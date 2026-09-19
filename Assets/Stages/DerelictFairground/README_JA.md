# Derelict Fairground — 廃墟遊園地

時が止まった遊園地の廃墟を飛ぶドローン配送ステージ。錆びた観覧車、線路の一部が崩落した
ジェットコースター、苔むしたメリーゴーランド、屋根が半壊したバンパーカー館、閉店した
チケットブース・売店、ひび割れたアスファルトのミッドウェイ、雑草・苔・水たまり・板切れに
侵食された敷地で構成している。

制作元はプロジェクト直下の `muse.blend`、Blenderのアクティブシーンは `DERELICT_FAIRGROUND`。
2026-09-15 に旧版（別AI作）を破棄し、**同じテーマでゼロから作り直した**もの
（`claude_mati.blend` / `codex_mati.blend` には触れていない）。

## ステージの構成

敷地 **190×160m**（フェンス付き）。基盤は雑草に侵食された土（上面 Y=17.22）で、その上に
アスファルト・コンクリートの舗装を重ねている（舗装上面 Y=17.30）。

| ゾーン | 内容 |
| --- | --- |
| 南：入口 | 駐車場（放置車両6台・駐車線）、崩れかけの入場ゲート（潜り抜け可、幅約16m×高さ9m）、チケットブース2、看板塔、発着パッド |
| 中央：ミッドウェイ | 幅10mの環状アスファルト路（約110×76m）、街灯20、ベンチ15、プランター7、ゴミ箱8、旗飾り6列、出店8（うち2棟は屋根が崩落） |
| 中央：広場 | 枯れた噴水広場、メリーゴーランド（柱・屋根・木馬10、木馬1体は転落）、バンパーカー館（西側屋根が崩落） |
| 東 | 観覧車1基（直径32m、軸高20m、吊りゴンドラ7、落下ゴンドラは運搬物）、観覧車広場、管理ブース |
| 南東 | ファンハウス（傾いた正面ファサード、割れた窓、看板） |
| 北 | ジェットコースター（全周約360m、リフト坂 21m、線路欠損部1箇所、支柱22＋倒壊7、坂の上で停止した列車3両、駅舎と屋根） |
| 西 | ドロップタワー（高さ32m、途中で止まったゴンドラ）、回転ブランコ（マスト・傾いた天蓋・チェーン・座席） |
| 緑化・装飾 | 枯れ木26（一部に葉）、茂み50、雑草240、苔40、水たまり16、ひび割れ70、板切れ45、ガラス片、蔦 |
| 運搬物 | 42個（後述） |

MeshRenderer 623個、43,425三角形。マテリアル19種（すべてBuilt-in Standard）。
最高点は観覧車頂部 Y=53.64m で、荷物出現高度 Y=63 より低い。

## 導入用アセット

- `DerelictFairground_Stage.prefab`：Collider・タグ・Staticを設定済み。**これを使うのを推奨。**
- `DerelictFairground.fbx`：編集元からのモデル。126個のGoalSocketを含む。
- `Materials/`：Built-inレンダーパイプライン用のStandardマテリアル19個。

現在開いていた `Assets/Scenes/1-1.unity` のオブジェクトやコンポーネントは**変更していない**。
Prefabはステージ形状の導入用で、ゲーム進行・UI・プレイヤーを含む完成シーンではない。

## 位置・縮尺

Prefabルートを **位置 (714.5, 0, 88.5) / 回転 (0, 0, 0) / Scale (1, 1, 1)** に置く。
内部の `ModelAxisCorrection`（Y軸180°）とFBXルートの回転は維持すること
（**回転補正方式は (b) CanyonRelay方式**）。

Blenderでは1単位=1m。Prefab配置後の対応は Unity(x, y, z) = Blender(x, z, y) + (714.5, 0, 88.5)。

- `PlayerSpawn` のUnityワールド座標 = **(662.8511, 17.5426, 42.8509)**
  既存プレイヤー開始位置と一致することをUnity MCPで検証済み。
  直下は発着パッド `SAFE_Pad_Start`（上面 Y=17.296）。プレイヤーのBoxColliderは半高0.245mなので
  底面 Y=17.298 と接する高さに合わせてある。
- ステージ全体のワールド範囲 = 中心(714.5, 88.5)、**190×160m**（X 619.5〜809.5、Z 8.5〜168.5）、最高点 Y=53.64m
- 舗装の上面 = Y 17.30、土の上面 = Y 17.22

> **注意**：このステージは既存の街（`mati` / `mic` / `moritenpure` など）と同じワールド座標を占める。
> 併用はできないので、使うときは街側のオブジェクトを非アクティブにするか、別シーンに配置すること。

## 既存コンポーネントとの対応

命名の接頭辞がそのまま設定ルールになっている。

| 接頭辞 | 準備済み | 用途 |
| --- | --- | --- |
| `SAFE_*` | 非Convex MeshCollider、`safe`タグ、Static（137個） | 地面・舗装・広場・駅舎・小屋・ベンチ・街灯・柵・枯れ木・放置車両など。着地面 |
| `OBSTACLE_*` | 非Convex MeshCollider、Untagged、Static（82個） | 観覧車、コースター線路・支柱・列車、ゲート、カルーセル支柱・屋根、タワー、ブランコ、屋根・看板。当たるとダメージ |
| `DECOR_*` | **Colliderなし**、Untagged、Static（362個） | 雑草・茂み・苔・ひび・水たまり・板・ガラス・旗・チェーン・吊りゴンドラ・木馬・蔦。すり抜ける |
| `GoalSocket_000`〜`125` | 126個の空オブジェクト | 既存Goalを番号順に配置 |
| `CARGO_Box_*` / `CARGO_Barrel_*` | BoxCollider、`Smallthings`タグ、Static解除（22個） | 木箱12・樽10 |
| `CARGO_Gondola_*` / `CARGO_BumperCar_*` | BoxCollider、`Bigthings`タグ、Static解除（12個） | 落下した観覧車ゴンドラ6・バンパーカー6 |
| `CARGO_DeadTree_*` | BoxCollider、`Tree`タグ、Static解除（8個） | 倒木 |
| `RecoveryVolume` | BoxCollider Size=(200,4,170)、Is Trigger、`resporn`付与済み、Rendererなし | 地面の下（Y 6〜10）の最終受け皿 |
| `PlayerSpawn` | 空オブジェクト1個 | 既存開始位置と一致 |

`safe`タグの有無がそのままダメージ判定になる。
`PlayerConllermix` は `safe` / `Luggage` / `Tama` / `Goal` 以外との衝突でダメージを与えるため、
**着地・接触しても問題ない物はすべて`safe`**、**当ててダメージを出したい物だけUntagged**にしてある。
雑草や旗などのすり抜けてほしい物にはColliderを付けていない。

## ゴールの引き継ぎ

既存`Goals`配下の126個のGoalを再利用し、`GoalSocket_000`〜`125`のワールド位置へ順番に移せば、
既存のUI・音・Particle・`goalring`参照をそのまま保持できる。

新規に判定を作る場合は、各Socketの中心で **4×0.12×4m** のBoxCollider。
Socketは接地面より0.06m高い位置にあるので、この寸法で判定の下面と床がほぼ一致する。

`GoalConller`は **OnCollisionStay** を使うため、ゴールの **Is Triggerはfalse**。
Goalタグは`Goal`。`Nokori1`、`smartphone`、`goalring`、`goalpariticle`の参照を維持すること。
`Goalrandam.Goals`と`Carryinformation.Goals`は同じ番号順の126要素を使用する。

Socketは敷地全体の3mグリッド候補（約1,900点）から、周囲4.4×4.4mが平坦で上方3.6mに
Collider付きの物がない点だけを選び、**相互間隔10m以上**で126点を採った。
駐車場・広場・ミッドウェイ・土の空き地・観覧車プラットフォーム・駅舎ホームなどに分散している。

## 運搬物

42個：`Smallthings`の木箱12個・樽10個、`Bigthings`の観覧車ゴンドラ6個・バンパーカー6個、`Tree`の倒木8本。
`Luggage`カテゴリは既存の`Luggagecreate`と既存Luggageプレハブを再利用する想定。

`PlayerConllermix` は `collision.transform.parent == null` を条件にしているため、
**プレイ開始前に運搬物をワールド座標を保ったままシーンルートへ移す**こと。
Staticにはしない（Prefab側で解除済み）。運搬物のピボットはメッシュ中央にある。

既存`TestLuggega`の`Boom`、`honboomhani`などの参照は各自で引き継ぐ。
同スクリプトはStart時に不足するRigidbodyとLineRendererを追加し、Colliderの体積から重量とHPを計算する。

## 既存コードの固定条件への対応

- `Goalrandam`：ゴール数126固定ループ → **GoalSocketをちょうど126個**用意した。
- `Luggagecreate` / `resporn` / `GoalConller`：荷物の出現・再出現が
  **X=637〜792、Y=63、Z=23〜154** に固定 → この範囲は敷地（190×160m）の内側に収まり、
  範囲内40×40=1600点からY=63で真下にレイを飛ばして **1600/1600が接地**することを確認済み。
- ステージ最高点は Y=53.64m。荷物の出現高度 Y=63 より低いので、荷物が地形に埋まって出現することはない。
- `PlayerConllermix`：一部のリスポーンが既存親オブジェクト基準のlocalPositionを使う → プレイヤーの親構造は変更していない。
- `GoalConller`など：`1-1` / `1-1Player2` のシーン名分岐がある。
- `PlayerConllermix.Restart()`：`1-1`を直接ロードする。

別名の新しいシーンとして公開する場合は、シーン名分岐とリトライ遷移先の調整が別途必要。

## 再書き出し

Blenderファイル内のTextデータ `DerelictFairground_Generate.py` に生成処理をすべて保存してある。
Blenderのテキストエディタから実行すると `DERELICT_FAIRGROUND` シーンの内容を全削除して
同じステージを再生成する（乱数シード固定、bmesh + データAPIのみ使用）。
生成順は 地面→ゲート→観覧車→カルーセル→噴水→バンパーカー館→ファンハウス→タワー→ブランコ→
コースター→出店→駐車場→備品→フェンス→植生・装飾→運搬物→GoalSocket→検証 で、
先に置いた物の占有円を避けながら配置している。スクリプト末尾で接地率・Socket検査を自動実行し
`DF_REPORT` として出力する。

FBX出力設定：Forward=-Z、Up=Y、Apply Unit=true、Apply Scalings=FBX Units Scale、
Apply Transform=false、Animation=false、Object Types=Mesh+Empty。カメラ・ライトは出力しない。
出力先はこのプロジェクトの `Assets/Stages/DerelictFairground/DerelictFairground.fbx`。

Unity側のPrefab化は `Assets/Editor/DerelictFairgroundSetup.cs` の `Build()` が行う
（ModelAxisCorrection付与、接頭辞ごとのCollider・タグ・Static設定、Standardマテリアル19種の生成・割当、
`RecoveryVolume` のRenderer除去とTrigger化・`resporn`付与）。
検証は `Assets/Editor/DerelictFairgroundValidate.cs` の `Validate()` が行う。
どちらもUnity MCPの `execute_code` から `DerelictFairgroundSetup.Build()` / `DerelictFairgroundValidate.Validate()` で呼べる。

形状や配置を編集した後は、GoalSocketの接地・上方クリアランスを再確認すること。

## 検証結果（2026-09-15）

Unity上でPrefabを配置し、街（`mati` / `mic` / `moritenpure` / `mictenper`）を非アクティブにした状態で
物理レイキャスト検査した結果。

- GoalSocket 126個：上方3.5mの障害物 **0件**、接地なし **0件**、接地面との隙間 最大0.060m
- 荷物落下範囲の接地率 **1600/1600**
- `PlayerSpawn` = (662.8511, 17.5426, 42.8509)、直下は `SAFE_Pad_Start`（`safe`、上面Y=17.296）
- MeshCollider 219個、BoxCollider 43個（運搬物42＋RecoveryVolume）、運搬物42個（全てStatic解除、内訳 Smallthings 22・Bigthings 12・Tree 8）
- SAFE系137個すべて `safe`タグ、OBSTACLE系82個すべてUntagged、DECOR系362個すべてColliderなし、SAFE/OBSTACLE/DECOR 581個すべてStatic
- `RecoveryVolume`：Trigger、ワールド範囲 X 614.5〜814.5 / Y 6〜10 / Z 3.5〜173.5、`resporn` 付与
- MeshRenderer 623個、43,425三角形、**欠落・エラーShaderマテリアル 0件**
- Unity ConsoleのError / Warning 0件
- Blender側でも同じ検査（Collider相当の物だけを対象にしたBVHレイキャスト）で同結果を確認

> 補足：`1-1` シーン上で街と重ねて測定すると街の建物に遮られるSocketが出るが、
> 同座標を占める前提の干渉であり、導入時に街側を非アクティブにすれば上記の通り0件になる。

Play Modeでのゲーム進行テストは未実施。
