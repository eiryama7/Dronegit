# オンライン対戦モード

`menue` シーン右上の「オンライン対戦 (Beta)」から、2人用のフレンドマッチを開始できます。通信は Unity Services の匿名認証、Multiplayer Sessions、Relay と Netcode for GameObjects を使用します。

## 初回セットアップ

### 1. Unityプロジェクトを開く

Unity 6.3（現在のプロジェクトは `6000.3.13f1`）でプロジェクトを開き、Package Managerの解決とスクリプトコンパイルが終わるまで待ちます。

必要な主要パッケージは、すでに `Packages/manifest.json` に登録されています。

- Multiplayer Services `2.3.3`
- Netcode for GameObjects `2.13.2`
- Unity Transport（依存パッケージ）

通常はPackage Managerで手動追加する必要はありません。取得エラーが出た場合は、Unity HubへサインインしてからUnityを開き直してください。

### 2. Unity Cloud Projectとのリンクを確認する

このリポジトリは次のCloud Projectにリンク済みです。

- Project name: `Drone`
- Organization: `eirama7`
- Cloud Project ID: `b31033c0-499d-4245-9846-f15c55222f03`

Unity Editorで `Edit > Project Settings > Services` を開き、上記と同じプロジェクトへリンクされていることを確認します。別のOrganizationやCloud Projectが表示されている場合は、そのまま実行せず、正しいUnityアカウントでサインインし直してリンク先を合わせてください。

### 3. Unity Dashboard側のサービスを確認する

Unity DashboardでこのCloud Projectを開き、次を確認します。

1. Authenticationが利用可能で、匿名サインインを使用できること。
2. Multiplayer Servicesが利用可能であること。
3. Relayが利用可能であること。
4. Editorとビルドで同じUnity Environmentを使用していること。特に変更していなければ既定の `production` を使用します。

この実装は部屋の作成・参加時にUnity Servicesを初期化し、プレイヤーを匿名認証します。ホストが部屋を作るとRelay接続を含む非公開Sessionを作成するため、RelayサーバーのアドレスやポートをInspectorへ手入力する必要はありません。

### 4. オンライン用シーンとPrefabを生成する

Unityメニューから `Drone Express > Online > Setup Online Mode` を1回実行します。完了すると、Consoleにセットアップ完了メッセージが出ます。

この処理は次を自動生成・設定します。

- `Assets/Scenes/1-1Player2.unity` を元に `Assets/Scenes/1-1Online.unity` を生成
- `Assets/Online/Generated/OnlineCargo.prefab` を生成
- `Assets/Online/Generated/OnlineProjectile.prefab` を生成
- `OnlinePlayer1.prefab`、`OnlinePlayer2.prefab`、`OnlineMatchManager.prefab` を生成
- `Assets/Online/Resources/OnlineNetworkAssets.asset` に上記Prefabを登録
- プレイヤー2体へ `NetworkObject`、`NetworkTransform`、`NetworkRigidbody`、オンライン操作を設定
- ゴール2個と `OnlineMatchManager` を設定
- 初期荷物用5地点と、配達後の再生成用12地点を設定
- 旧ローカル対戦ロジックと旧シーン内荷物をオンラインシーンから無効化・除去
- プレイヤーのワールド座標を維持し、旧FPS表示・探索矢印・落下スクリプトを除去
- シーン直置きのNetworkObjectをなくし、ホストが登録済みPrefabから動的生成
- `1-1Online` をBuild Settingsへ追加

このメニューは何度実行しても構成を作り直せます。ただし、`1-1Online.unity` は `1-1Player2.unity` を元に上書き生成されます。オンラインシーンへ直接加えた手修正は消える可能性があるため、恒久的な地形・オブジェクト変更は元の `1-1Player2` または `OnlineModeSetup.cs` に反映してから再生成してください。

### 5. Editor上で構成を検証する

`Window > General > Test Runner` を開き、EditModeで `DroneExpress.Online.Tests` を実行します。6テストでルール・生成物の構成・元シーンとの出現座標の一致を確認します。PlayModeの `DroneExpress.Online.PlayModeTests` では、キーボード・仮想ゲームパッド・2本指スティック・下降後の停止処理の4テストを実行します。これらは実機の入力や実通信の成功を保証するものではありません。下記の2台テストも必要です。ビルド前には `OnlineBuildValidation` が参照切れ・旧スクリプトの混入・出現位置などをチェックし、不正な構成ならビルドを停止します。

続けて `Assets/Scenes/menue.unity` を開き、Playを押します。Consoleに赤いエラーがなく、右上に「オンライン対戦 (Beta)」が表示されることを確認してください。

## 2台での接続確認

Relayを含む実通信の確認には、同じプロジェクト内容から作った2つのクライアントが必要です。最も簡単なのは「Unity Editor 1台 + Standaloneビルド 1台」です。

1. `File > Build Profiles` を開き、対象プラットフォームを選びます。
2. Scene Listに `menue` と `1-1Online` が含まれ、どちらも有効であることを確認します。
3. Standaloneビルドを作成して起動します。
4. Editor側でも `menue` をPlayします。
5. 片方で「オンライン対戦 (Beta)」→「部屋を作る」を押します。
6. 表示された参加コードを、もう片方の「参加コード」欄へ入力して「コードで参加」を押します。
7. 参加者表示が `2/2` になったら、両方で「準備完了」を押します。
8. 両クライアントが `1-1Online` へ移動したら、操作案内を確認してもう一度「準備完了」（Enter／STARTでも可）を押します。2人の確認後、3秒のカウントダウンで操作可能になります。
9. 荷物の取得・配達、スコア同期、射撃ダメージ、撃墜後の復帰を確認します。
10. ゲストの切断・再接続後に同じ機体の操作とカメラが復旧すること、ホスト退出時に終了できることを確認します。

両者の機体・所有権・カメラの読み込みと、対戦シーンでの明示的な準備確認が完了するまで開始カウントダウンは待機します。読み込み中は黒画面ではなく準備中の表示と退出ボタンが出ます。読み込み待ちは60秒で打ち切りますが、読み込み完了後の操作案内・準備確認には時間制限を設けていません。

同じEditorを二重にPlayするだけでは2クライアントになりません。2つの端末またはEditorとビルドを使用してください。また、接続する2クライアントは同じコミット・同じ生成Prefabを使ってください。

## 遊び方

1. ホストが「部屋を作る」を押し、表示された参加コードを相手へ共有します。
2. ゲストがコードを入力して参加します。
3. ロビーで2人とも「準備完了」を押すと、`1-1Online` へ移動します。
4. 対戦シーンでも2人が「準備完了」を確認すると、3秒のカウントダウンで開始します。

移動処理は `1-1` の `PlayerConllermix` の飛行部分をオンライン用に分離しています。加速25、上昇力8.5、最大速度20（低速10）、傾き10度、旋回1.5度／物理フレーム、質量・抵抗・下降後の停止待ちを引き継ぎます。オフラインのHP/UI/static状態は共有しません。

| 操作 | キーボード | ゲームパッド | タッチ |
|---|---|---|---|
| 前後・左右 | WASD／矢印 | 左スティック | 左スティック |
| 旋回 | Q／E | 右スティック左右 | 右スティック左右 |
| 上昇・下降 | Space／左Shift | 右スティック上下 | 右スティック上下 |
| 低速 | 左Ctrlを保持 | LB／L1を保持 | 低速 切替 |
| 荷物を離す | R／C | A／×（南ボタン） | 荷物を離す |
| 射撃 | K／Enter | RB／R1 | 射撃 |
| 視点切替 | F | B／○（東ボタン） | 視点切替 |
| 対戦前の準備完了 | Enter | START／Options | 準備完了 |

荷物は `1-1` 同様、接触で自動取得します。取得判定はホストで検証し、離した後は1秒間のつかみ直し防止があります。運搬中は機体の所有者へ荷物の物理操作権を移し、`1-1` の通常荷物と同じ SpringJoint（spring=5、maxDistance=1.5、荷物側anchor=(0,0.5,0)、運搬中mass=0.05、linearDamping=2）で吊ります。茶色の紐を両端間に描画し、解除時には現在位置と速度を保ってホストに操作権を戻します。

運搬中は黄色の配送先・距離を表示し、画面外では矢印で方向を案内します。ゴールには受け取り用トリガーを追加し、参加側の荷物もホストが配達判定します。弾丸は正面20度・100m以内の相手に、毎秒最大8度だけ向きを補正します。遮蔽物越し・後方への追尾はしません。

現在の通信プロトコルは4です。ホストと参加側は同じ最新版でビルドし直してください。WebGLではユーザーによる動作確認済みです。iOS／Androidの監査・設定・検証範囲は [MOBILE.md](MOBILE.md) を参照してください。

Input System 1.19.0（導入済み）をオンライン入力に使用し、機種ごとの旧Joystick軸番号には依存しません。オフライン互換のため Active Input Handling は Both のままです。タッチUIはモバイル／タッチ端末で表示し、PCでも右上の「タッチ操作 切替」で表示できます。左右の指を独立管理し、フォーカス喪失・UI非表示・退出時に入力を解除します。日本語は既存のLINE Seed JPフォントを使用します。

ホスト・参加側を同じ最新版で再ビルドし、新しい部屋で接続してください。今回の変更にSetup Online Modeの再実行は不要です。

## ルール

- 制限時間は3分、配達1個につき100点です。
- 同点の場合は60秒の延長戦になり、延長中は次の配達を決めた側が勝利します。
- HPは3。HPが0になると5秒後に復帰し、復帰後2秒は無敵です。
- 対戦中にゲストが切断した場合は30秒間、再接続を試みます。
- 最初の荷物5個は、中央付近に配置した5つの `Initial` 地点から生成します。
- 配達後の荷物も完全ランダム座標にはせず、12個の `Respawn` 地点から、プレイヤー・既存荷物・直前地点を避けて選びます。
- ゲーム状態、スコア、荷物、攻撃判定はホスト側を正として同期します。

## トラブルシューティング

### 「オンライン接続に失敗しました」と表示される

- Mac/PCがインターネットへ接続できるか確認します。
- Unity HubとUnity Editorで正しいUnityアカウントにサインインしているか確認します。
- `Project Settings > Services` のCloud Projectが本書のIDと一致するか確認します。
- DashboardでAuthentication、Multiplayer Services、Relayが利用可能か確認します。
- Consoleの最初の赤いエラーを確認します。後続エラーは最初のエラーから派生している場合があります。

### 相手が参加コードで入れない

- コードの前後に空白が入っていないか確認します。入力は大文字へ自動変換されます。
- 参加人数がすでに2人、または両者Ready後で部屋がロック済みではないか確認します。
- ホストが部屋を退出していないか確認します。
- 両方が同じバージョンのビルドを使っているか確認します。

### 対戦開始時にシーンが見つからない

`Drone Express > Online > Setup Online Mode` を再実行し、`File > Build Profiles` のScene Listで `Assets/Scenes/1-1Online.unity` が有効になっているか確認します。

### NetworkPrefabやハッシュ不一致のエラーが出る

両クライアントを同じプロジェクト状態へ揃え、セットアップメニューを再実行してから両方を再ビルドしてください。片方だけ古い `OnlineCargo` / `OnlineProjectile` を使用すると接続できません。

通信プロトコルは現在 `3` です。旧ビルドとは接続できません。両側を更新し、古いブラウザータブを閉じて新しい部屋で確認してください。

### WebGLでScript errorまたは設定JSONの404が出る

`Script error` は概要表示なので、ブラウザーConsoleの最初の例外を確認します。今回の `fps.Start / fps.Update` の例外は、旧FPSスクリプトの除去と未設定参照のガードで対処しています。

`StreamingAssets/UnityServicesProjectConfiguration.json` の404は別の配信問題です。Unity Servicesがビルド時に生成する設定ファイルも、ビルド出力のStreamingAssetsフォルダーを保って配信する必要があります。WebGLのdata/framework/wasmだけを更新した場合は、設定ファイルが配信されているか確認してください。404単独と実行停止の原因を混同せず、例外スタックで切り分けます。

### ローカル通信の自動回帰確認

DevelopmentのmacOSビルドに限り、実行引数 `--online-smoke=host` と `--online-smoke=client` を付けて同じアプリを2プロセス起動できます。127.0.0.1:18777だけを使い、クラウドの部屋は作りません。生成・カメラ・配達・復帰・再接続・結果同期・メニュー復帰を検証し、各ログの `SMOKE COMPLETE ... failures=0` で成否を確認します。これはRelayやWebGLの検証を代替しません。

実Relayを使用する場合は、ホストに `--online-smoke=relay-host`、参加側に `--online-smoke=relay-client --online-code=ホストのログに出たコード` を指定します。こちらは実際にUnity Servicesへ接続して非公開ルームを作成し、専用の認証プロファイル `online_smoke_host` / `online_smoke_client` を使用します。通常のサービス使用量として扱われます。両方を100秒以内に起動してください。通常終了時は退出し、ホストは部屋を削除します。詳細な今回の確認範囲は `VALIDATION.md` を参照してください。

### ホストが切断した

現在はホスト移行に対応していないため、その対戦は終了します。ホストが新しい部屋を作り、参加コードを共有し直してください。ゲスト側の一時的な切断は最大30秒間再接続を試みます。

## 関連コード

- セッション・Relay・メニューUI: `Assets/Online/Runtime/OnlineSessionController.cs`
- 対戦進行と荷物生成: `Assets/Online/Runtime/OnlineMatchManager.cs`
- ルール定数と再生成地点選択: `Assets/Online/Runtime/OnlineMatchRules.cs`
- 自動セットアップ: `Assets/Online/Editor/OnlineModeSetup.cs`
- EditModeテスト: `Assets/Online/Tests/EditMode`
