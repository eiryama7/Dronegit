# iOS / Android オンライン対応

## 実施内容（2026-09-20）

オンラインのRuntime全スクリプト、Editorの生成・ビルド検証、asmdef、使用パッケージ、Player Settings、既存テストを確認しました。WebGLでの動作確認はユーザー報告。今回の対応はネイティブiOS/Androidアプリ向けです。

| 対象 | 確認・対応 |
| --- | --- |
| OnlineSessionController | WebGL=WSS、ネイティブ=DTLSとTransport設定の一致を維持。モバイルの明示的ソフトキーボード、全角コード正規化、画面内に収まるロビーパネル、接続中の自動スリープ抑制を追加 |
| OnlineMatchControls / OnlineTouchStick / OnlineControlInput | Input Systemで指ごとに操作。ノッチ内の1920×1080基準レイアウトを画面にフィット。ネイティブHUD・退出ボタン、タッチ用の準備説明。Pause時も指ID・入力を解除。UI入力モジュールの競合を抑止 |
| OnlinePlayerController / SceneOneFlightMotor | 所有者の物理計算、既存キーボード/パッド/タッチ入力を維持。アプリ中断後の復帰処理中は操作禁止。スマホでは小さなIMGUI HUDをuGUI版へ置換 |
| OnlineSceneBootstrap / OnlineNetworkAssets | プラットフォーム依存のシーン内ハッシュを避けるPrefabスポーンを維持。読み込み中の退出ボタンも安全領域内へ。日本語フォントをResourcesから同梱 |
| OnlineCargo / OnlineRopePhysics / OnlineGoal | 運搬中の所有者側SpringJoint、紐シェーダーのResources同梱、ホストの配達判定を確認。モバイル用に物理の係数や権限は変更しない |
| OnlineProjectile / OnlineProjectileSteering | ホスト側の弾丸・追従・寿命を維持。ネイティブ非対応APIなし |
| OnlineMatchManager / OnlineMatchRules / CargoSpawnPoint | 準備・3秒カウント・試合・延長・ゲスト再接続・スポーン地点の処理を確認。通信パケット構造とProtocolVersion=4を維持 |
| OnlineSmokeProbe / AssemblyInfo / asmdef | スモーク試験用入力・テストプロファイルはEditor/Standalone開発ビルドのみ。モバイル製品ビルドには含めない。UnityEditorコードはEditorアセンブリに分離 |
| OnlineModeSetup / OnlineBuildValidation / OnlineMobileBuildSettings | 既存シーンを再生成せず、Android INTERNET・ARM64、両OSのIL2CPPを設定。横画面とオンライン/メニューシーンをビルド前に検証 |

## 中断時の仕様

- iOS/Androidでホーム画面・ロック・別アプリへ移ってPauseすると、復帰時にルームを退出してメニューへ戻ります。ホストが中断した場合、そのルームの対戦は終了します。ゲストが中断した場合、ホスト側は従来の切断猶予後に処理します。
- ソフトキーボード表示によるFocus喪失だけでは退出しません。
- フォアグラウンドでのゲスト通信断は従来どおり30秒の再接続処理です。ホスト移譲・バックグラウンドでの対戦継続・OSによる強制終了後の試合復元は実装していません。
- `Application.runInBackground`だけでスマホのバックグラウンド実行は維持できません。[Unity公式仕様](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-runInBackground.html)
- セーフエリアは`Screen.safeArea`を使用します。[Unity公式仕様](https://docs.unity3d.com/ScriptReference/Screen-safeArea.html)

## セットアップ

1. Unity Hubで **6000.3.13f1** に Android Build Support（SDK/NDK/OpenJDKを含む）、iOS Build Support を追加してください。この作業時点では両方未導入です。エディターの更新や別バージョンへの移行は不要です。
2. Unityで `Drone Express > Online > Prepare Mobile Settings` を実行します。今回こちらで適用済みですが、設定変更後にも再実行できます。既存の署名鍵、Bundle ID、SDK指定、オフライン入力設定は変更しません。
3. `File > Build Profiles` にAndroidまたはiOSのプロファイルを作り、対象に切り替えます。Scene Listには `menue` と `1-1Online` を必ず含め、起動シーンを `menue` にします。オフラインモードも配布する場合は従来の全シーンを残してください。
4. `Drone Express > Online > Validate Online Assets` を実行します。`Setup Online Mode`はシーンを再生成するため、今回のモバイル対応では実行不要です。
5. Android: 初回は実機テスト用APKを作成します。IL2CPP、ARM64、Internet Access=Require、Landscapeを確認してください。既存の署名設定・アプリIDは維持しています。鍵のパスワードはユーザー自身で設定してください。
6. iOS: Xcodeを用意し、UnityからXcodeプロジェクトを書き出します。XcodeのSigning & Capabilitiesで自分のTeam・Provisioningを選択し、接続したiPhone/iPadへ実行します。Appleの証明書や署名情報はこの作業では操作していません。
7. 両方とも同一Cloud Project/環境・同一ゲームコードでビルドします。片方をホスト、もう片方をゲストにして新しいコードで接続してください。WebGLとの組み合わせも別途確認します。

### 入力設定の注意

既存のオフラインコードが旧Input APIを使うため、Active Input Handlingは現在Bothを維持しています。オンラインだけはInput Systemを使用します。Androidビルド時にBothの警告が出る場合は、その警告を放置して製品化せず、オフライン入力移行またはオンライン専用構成の検討が必要です。全体をNew Onlyへ切り替えるとオフライン操作を壊す可能性があります。

## 実機チェック（未完了）

Unity 6000.3.13f1 Editorでコンパイルエラー0件、EditMode **15/15**、PlayMode **8/8** が成功しました。オンライン資産検証とAndroid/iOSの設定検証も成功しています。PlayModeでは既存のパッド・キーボード・2本指入力、Pause後の指解除、UIボタンの安全領域、紐の係数、弱追従を確認しています。画面比率のテストは計算とUI矩形の検証であり、実機の表示・押しやすさの確認とは別です。

| テスト | 合格条件 |
| --- | --- |
| Android↔Android / iOS↔iOS / Android↔iOS / 各OS↔WebGL、ホスト・ゲスト両方 | 入室→両者準備→3秒→カメラ・動きが同期 |
| 2本指移動＋3本目の射撃・荷物解除 | 左右入力が干渉せず、離した指だけ停止 |
| コード入力・貼り付け・キーボード閉じる | 全角/小文字が正規化され、画面が閉じたり勝手に入室しない |
| iPhoneノッチ/ホームインジケーター、Androidナビ領域、4:3タブレット | ボタン・退出・配送先が画面内にあり、押せる |
| 荷物取得・紐運搬・解除・配達、被弾・死亡・復帰 | 双方で表示・スコア・所有者が一致 |
| ホーム/画面ロック→復帰、作成・参加中に中断 | 入力が残らず、メニューへ戻って新しいルームに参加できる |
| 通信断・Wi-Fi/モバイル回線切替 | 復旧または理由を表示して終了。無限ローディングにならない |
| 3分以上の試合を複数回 | 熱・FPS・バッテリー・メモリを実機で確認（この監査は性能保証ではありません） |

ビルドモジュールと実機がないため、APK/AAB・Xcodeプロジェクトのビルド、IL2CPPリンカー、端末キーボード、実端末間の通信、ストア提出要件は未検証です。Editorの自動テスト成功は、端末上での動作保証ではありません。
