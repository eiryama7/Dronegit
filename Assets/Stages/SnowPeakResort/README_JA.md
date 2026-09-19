# Snow Peak Resort — ALPINE EXPRESS

編集元はプロジェクト直下の `grok.blend`、開くシーンは `ALPINE_EXPRESS`。
元の `SNOW_PEAK_RESORT` と `Original_Default_Backup` は保持。
作業開始時の独立バックアップは `grok_before_resort_20260917_003137.blend`。

## ステージの遊び

- 緑の森林周回路：広めの迂回路。壊れ物をゆっくり運ぶ選択肢。
- 青のゲレンデ横断路：見通しのよい斜面を横断する短い経路。
- オレンジの氷の回廊：幅約15m、高さ約12m。吊り荷の揺れを抑えて通る経路。
- 中央高架橋：上を越えるか、橋下の空間を通るかを選べる。
- 麓→中腹→山頂に14拠点、9地点ずつ計126の配送位置。屋根や樹木との距離を確保。
- 配送地点は4×4m、吊り荷用に上方10mを幾何検証。

ホテル、森林ロッジ、市場、上下リフト駅、救助ガレージ、氷河研究拠点、観測所、山頂展望台、凍結湖を配置。
風のマーカーは将来の拡張用。現時点のルート選択は地形・障害物だけで成立するよう設計。
ゴンドラは静的モデル。降雪・風・雪崩のランタイム処理は含まない。

## Blenderの構造

`ALPINE_EXPRESS`：部品単位で編集できるシーン。
`ALPINE_EXPRESS_EXPORT`：ゲーム向けに区域・材質・衝突区分でまとめたシーン。
`AE_Overview`、`AE_Village`、`AE_Adventure`：確認用カメラ。ゲーム向けFBXには含めない。

Blender内座標はステージ中心を(0,0,0)、Zが高さ、単位はm。
従来のモデルのようなワールド座標直書きではない。
Unity上のステージルートの配置は (714.5,0,88.5)。
PlayerSpawnの期待ローカル座標は Unity(-51.6489,17.5426,-45.6491)、
期待ワールド座標は (662.8511,17.5426,42.8509)。

## Unityで使う

1. `SnowPeakResort.fbx` と `import_manifest.json` をUnityにインポート。
2. メニュー `Tools > Snow Peak Resort > Build Stage Prefab` を実行。
3. 同フォルダに `SnowPeakResort_Stage.prefab` とStandard材質が生成される。
4. Prefabをシーンに配置。既存の街と同位置を占めるため、新規シーンか地形を切り替える構成で使用。

生成処理はプレビューシーンで行い、現在開いているシーンには変更を加えない。
PlayerSpawnの座標を検査してFBXの180度補正を必要に応じて適用。
設定メモだけではColliderにならないため、この生成処理で実際のColliderを追加する。
SAFEには `safe` タグと固定MeshCollider、OBSTACLEには固定MeshCollider、
DECORにはColliderなし、CARGOにはBoxCollider・カテゴリタグ・Static解除を設定。

Unity Editor接続が利用できなかったため、上記インポーターのUnity内実行・Prefab生成・Play Mode検証は未実施。
`SnowPeakResort_Stage.prefab` はこの納品時点ではまだ生成されていない。

## 既存ゲームとの接続

この成果物はステージモデルと配置情報で、プレイヤー・UI・ゲーム進行は既存シーンから引き継ぐ。

- `GoalSocket_000`〜`125` のワールド座標に既存126個のGoalを番号順に移す。
- `GoalConller`はOnCollisionStayを使用するため、GoalのBoxColliderはIs Trigger=false、サイズ(4,0.12,4)。Socketから配置すれば下面は床と一致。
- `Carryinformation.Goals` と `Goalrandam.Goals`、音・UI参照を維持する。
- CARGO 42個はSmallthings 24、Bigthings 8、Tree 6、Car 4。TestLuggegaと既存の爆発エフェクト参照を引き継ぐ。
- 既存コードは運搬対象のparent==nullを要求するため、CARGOをワールド位置を保持してシーンルートへ移す。
- `RecoveryVolume`にTrigger BoxColliderを付ける場合のUnityサイズは(252,4,272)。既存のrespornはLuggageタグのみ対応。他カテゴリの回収にはゲーム側の拡張が必要。
- 既存コードの出現範囲X637〜792、Y63、Z23〜154は床で覆われている。
- 既存のシーン名分岐・リトライ先固定は別シーン導入時に調整が必要。

## 検証

`validation.json`：Blenderの実メッシュを使用したBVHレイ検査。

- GoalSocket 126、各中心と周囲9点、計1,134点。接地あり・上方10mに障害物なし。
- 床面からSocketまで0.06m。検査開始点のオフセット込みの最大距離0.10m。
- 荷物出現範囲41×41=1,681点、地面欠落なし。
- 荷物42個と固定背景メッシュの表面交差なし（最終形状で検査）。
- 約8.1万三角形（フォント変換分を除く編集メッシュ）。出力は500メッシュ。

未検証：実際の機体・荷物Colliderによる飛行操作、全経路の掃引検査、プレイ時の処理負荷、配送ループ。
幾何検査は遊びやすさの代わりにはならないため、ゲームへの統合後に試遊して調整する。

## 再制作

`Tools/SnowPeak/` のbuild → refine → finalize → polish → exportが制作ソース。Blender内Textにも保存。
新規シーン用の制作スクリプトであり、既存ALPINE_EXPRESSに無条件で再実行するものではない。
validate_resort.pyは読み取り専用で再検査可能。
