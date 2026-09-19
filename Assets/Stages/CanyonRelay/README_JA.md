# Canyon Relay — 峡谷研究基地

赤い峡谷、水路、太陽光設備、研究棟を配置したドローン配送ステージ。
制作元はプロジェクト直下の `codex_mati.blend`、Blenderのアクティブシーンは `CANYON_RELAY`。
制作前の状態は `codex_mati_before_stage.blend` と、同ファイル内の `Original_Default_Backup` シーンに保存。

## 参考画像に合わせた更新（Revision 02）

監視塔2棟、円形設備塔、レーダードーム、通信鉄塔、衛星アンテナ、岩場の段差、外階段、手すり、屋上空調・機械バルコニー、コンテナ、燃料タンク、道路標示、植生、上流と下流の滝を追加。
配送地点126個の位置は維持。新しい設備に近接した箱2個を移動した。
水と滝は静的なメッシュ表現で、流体シミュレーションやアニメーションは付けていない。

更新前のBlenderデータは `codex_mati_before_reference.blend`。
Unity側にも `CanyonRelay_Stage_BeforeReference.prefab` と、その独立した参照メッシュ `CanyonRelay_BeforeReference.fbx` を保存。

## 参考画像に合わせた更新（Revision 03 / Blender側のみ）

`codex_mati.blend` を参考画像（峡谷に囲まれた研究基地）に寄せて更新。**Unity側（FBX・Prefab）は未再書き出し**。
更新前のBlenderデータは `codex_mati_before_rev03.blend`。

- 南北の縁に岩の稜線 `OBSTACLE_Canyon_S_*` / `OBSTACLE_Canyon_N_*`、西側と四隅に高いメサ `OBSTACLE_Mesa_*` を追加（計34個、`unity_collider: MeshCollider non-convex`）。床下の崖面には `DECOR_Talus_*`。
- `BOOM_Habitat_*` 8棟の壁材を `CR_Teal` → `CR_Ivory` に変更し、ティールの腰壁・各階の窓帯・屋根下フェイシア・はしご・配管ライザー・機械バルコニー上の空調ユニットを `DECOR_*` で追加。
- 地上に資材ヤード（パッド・コンテナ・ドラム缶・木箱）、トラック・フォークリフト、サボテン・低木、黄色い配管ラック（x=-44.5 / +47.2、高さ3.8m）、道路の縁線を追加。
- 配送デッキ・GoalSocket・運搬物・PlayerSpawn の位置は変更なし。各Socket中心と周辺8点から上方3.5mのレイ検査で障害物0件を再確認。

Unityへ反映する場合は `Export_Unity_Optimized.py` で再書き出しし、新規 `OBSTACLE_*` 34個に非Convex MeshCollider を付与すること。

## 導入用アセット

- `CanyonRelay_Stage.prefab`：向きの補正、Standardマテリアル、Collider、運搬物のタグを設定済み。
- `CanyonRelay.fbx`：編集元からのモデル。126個の空オブジェクトも含む。
- `Materials/`：このプロジェクトのBuilt-inレンダーパイプライン用マテリアル22個。

現在開いていた `Assets/Scenes/1-1.unity` のオブジェクトやコンポーネントは変更していない。
Prefabはステージ形状の導入用で、ゲーム進行・UI・プレイヤーを含む完成ゲームシーンではない。

## 位置・縮尺

Prefabルートの位置を **(714.5, 12, 88.5)**、回転を **(0, 0, 0)**、Scaleを **(1, 1, 1)** にする。
内部の `ModelAxisCorrection` とFBXルートの回転は維持すること。
FBXを直接置くより、補正済みPrefabの利用を推奨。

Blenderでは1単位=1m。Blenderの(x, y, z)は、補正済みPrefabでUnityの(x, z, y)へ対応する。
`PlayerSpawn` のUnityワールド座標は **(662.8513, 17.5426, 42.8509)**。既存プレイヤー開始位置に一致することをUnity MCPで検証済み。
床は約222×192m。配送デッキは14か所、地表からの高さは0 / 4 / 8 / 16 / 20m。

## 既存コンポーネントとの対応

| 対象 | 準備済み | 導入時の設定 |
| --- | --- | --- |
| `SAFE_*` | BoxCollider、`safe`タグ | そのまま床・安全な着陸面として使用 |
| `OBSTACLE_*` | 非Convex MeshCollider | 固定障害物。Rigidbodyを付けない |
| `BOOM_*` | BoxCollider | 必要な部品だけ既存`Boomgame`を付与 |
| `CARGO_*` | 子に見た目を保持、ルートにBoxCollider、カテゴリタグ | 既存`TestLuggega`を設定し、物理演出の参照を引き継ぐ |
| `GoalSocket_000`〜`125` | 126個の位置、Unityで上向きの回転 | 既存Goalオブジェクトを番号順に配置 |
| `RecoveryVolume` | 回収領域の配置点 | BoxColliderのSize=(224,2,194)、Is Trigger=true、既存`resporn` |

Blenderのカスタムプロパティは設定メモ。C#コンポーネントやUnityタグを自動生成する機能ではない。

## ゴールの引き継ぎ

既存`Goals`配下の126個のGoalを再利用し、`GoalSocket_000`〜`125`のワールド位置へ順番に移動すれば、既存のUI・音・Particle・goalring参照を保持しやすい。
既存のGoalの当たり判定を移す場合は、配送面内に収まるよう寸法を確認する。
新規に判定を作るなら、各Socketの中心で **4×0.12×4m** のBoxColliderを使う。
Socketは床上面より0.06m高い位置なので、この寸法なら判定の下面と床が一致する。

`GoalConller`は **OnCollisionStay** を使うため、ゴールの **Is Triggerはfalse**。
Goalタグは`Goal`。`Nokori1`、`smartphone`、`goalring`、`goalpariticle`など既存コンポーネントの参照を維持する。
`Goalrandam.Goals`および`Carryinformation.Goals`は同じ番号順の126要素を使用する。
見た目のデッキは常時表示し、Goalの有効/無効切替とは分けてある。

## 運搬物

42個：Smallthingsの箱28個、Bigthingsの発電機4個、Treeの砂漠樹木6個、Carの作業車4台。
`Luggage`カテゴリは既存の`Luggagecreate`と既存Luggageプレハブを再利用する想定。
運搬物のColliderはルートにあり、子の形状を含む範囲に設定している。

既存`TestLuggega`の`Boom`、`honboomhani`などの参照を引き継ぐこと。
同スクリプトはStart時に不足するRigidbodyとLineRendererを追加し、Colliderの体積から重量とHPを計算する。
運搬物は開始前にステージの子から**シーンルートへワールド座標を維持して移す**と、既存コードの`parent == null`判定も維持しやすい。
運搬物の親子構造では、本体とその見た目の子は一緒に移す。Staticにはしない。

## 既存コードの固定条件

Unity MCPで確認した現行コードには以下の固定条件がある。

- `Goalrandam`：ゴール数126を固定ループで使用。
- `Luggagecreate`、`resporn`、`GoalConller`：荷物再出現範囲はX=637〜792、Y=63、Z=23〜154。
- `PlayerConllermix`：一部のリスポーンは既存親オブジェクト基準のlocalPositionを使用。プレイヤーの親構造を維持する。
- `GoalConller`など：`1-1`、`1-1Player2`等のシーン名分岐がある。
- `PlayerConllermix.Restart()`：`1-1`を直接ロードする。

本ステージは固定出現範囲の下に床があり、ゴール数と開始位置を合わせてある。
別名の新しいゲームシーンとして公開する場合は、シーン名分岐・リトライ遷移先を別途調整する必要がある。
`Boomgame`を建物本体に付ける場合、屋上デッキや装飾も一緒に壊すかはUnity側で親子構造を決める。Unity向けの装飾は区域単位で結合しているため、破壊対象の装飾はBlender側から個別に再書き出しして親子構造を組むこと。

## 再書き出し

Blenderファイル内のTextデータ `Export_Unity_Optimized.py` に、今回使用した区域別装飾結合とFBX出力の処理を保存してある。アクティブシーンが `CANYON_RELAY` の状態で使用する。出力先はこのプロジェクトの `Assets/Stages/CanyonRelay/CanyonRelay.fbx`。
ネイティブの装飾4,259個を、40m単位の区域とマテリアルで268メッシュにまとめている。制作元の個別オブジェクトは保持し、一時シーンで出力用データを生成する。
単純にすべての編集可能オブジェクトを出す場合は、Blenderの `CanyonRelay_EXPORT` コレクション内を選択してFBX出力する。
Forward=-Z、Up=Y、Apply Unit=true、Apply Scalings=FBX Units Scale、Apply Transform=false、Animation=false。
カメラ・ライト・元のバックアップシーンは出力しない。
`Apply Transform=true`は空オブジェクトの階層で位置の軸が一致しなかったため、使用しない。
形状や配置を編集した後は、Prefab側のCollider範囲・Socket配置も再確認する。

## 検証結果

Unity上で126個のGoalSocket、42個の運搬物、BoxCollider362個、MeshCollider84個を確認。
モデルは149,844三角形、MeshRenderer796個。欠落・エラーShaderマテリアルなし。
Blenderの形状とUnityの実Colliderの両方で、各Goalの中心・周辺9点から上方3.5mまでのレイ検査を行い、障害物0件を確認。
Blenderの運搬物中心から上方の静的形状も確認し、新規設備の下への埋まりを解消した。
`PlayerSpawn`の位置は更新前と一致。現在の `1-1` シーンへの配置や置換はしていない。
Unity ConsoleのErrorは検証時0件。Play Modeでのゲーム進行テストは未実施。
