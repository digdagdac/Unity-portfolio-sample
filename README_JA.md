# Unity・C# ゲームプログラマー作品集 ｜ KIM HYESEONG

日本語 · [한국어](README.md)

ボス戦で攻撃を中断する判断と、施設を出入りするときの状態管理を、2つのデモで紹介します。

| デモ | 試せること | 最初に読むコード |
| --- | --- | --- |
| [ボス戦](Assets/MuloroCombatDemo/Scenes/PortfolioCombatDemo.unity) | ボスのHPを減らし、行動の変化と反撃のタイミングを確認する | [PortfolioOfflineBoss.cs](Assets/MuloroCombatDemo/Scripts/Portfolio/PortfolioOfflineBoss.cs) |
| [薬草の国（약초나라）](Assets/Scenes/PortfolioSampleDemo.unity) | 入場、順番待ち、施設への案内、精霊の配置、退場を試す | [FacilityBase.cs](src/Yakchonara.PortfolioSample/Facility/FacilityBase.cs) |

## 実行環境

Unity で遊ぶ場合は **Unity 6000.0.72f1** を使います。施設のロジックだけなら、**.NET 10 SDK** でコンソールデモとテストを実行できます。

```sh
git clone https://github.com/digdagdac/Unity-portfolio-sample.git
cd Unity-portfolio-sample
```

Unity Hub でこのフォルダーを開きます。初回はパッケージの取得とインポートが終わるまで待ちます。`src` はローカルパッケージの参照先なので、`Assets` と同じ階層に置いたままにしてください。

## 1. オフラインのボス戦

[PortfolioCombatDemo.unity](Assets/MuloroCombatDemo/Scenes/PortfolioCombatDemo.unity) を開いて **Play** を押すと、ベルフェゴールとの戦闘が始まります。Game ビューをクリックしてから、WASD または矢印キーで移動します。ボスに近づき、Space またはマウスの左ボタンで攻撃します。

### ボスの攻撃をいつ止めるか

攻撃の種類が増えても、死亡や気絶の判定が後回しにならないように、行動の優先順位をビヘイビアツリーの上位で決めています。

- [PortfolioSinglePlayerBootstrap.cs](Assets/MuloroCombatDemo/Scripts/Portfolio/PortfolioSinglePlayerBootstrap.cs) の `WireSceneActors` でプレイヤーとボスを互いの攻撃対象に設定します。カメラは `LateUpdate` でプレイヤーを追いかけます。
- [PortfolioOfflineBoss.cs](Assets/MuloroCombatDemo/Scripts/Portfolio/PortfolioOfflineBoss.cs) の `BuildBehaviorTree` では、死亡、気絶、フェーズ移行の順に判定してから通常の戦闘行動を選びます。
- `EndAttack` で攻撃が終了または中断した時点から、次の攻撃まで **1.15秒** の間隔を設けます。長い連続攻撃の後にも反撃の機会が残ります。

| ボスの残りHP | 攻撃パターンの選択比率 |
| --- | --- |
| 85%超 | 基本攻撃のみ |
| 40%超、85%以下 | 基本攻撃 40%、連続攻撃 60% |
| 0%超、40%以下 | 基本攻撃 10%、スマッシュコンボ 40%、パンチからの遠距離攻撃 30%、パンチからのダッシュ 20% |

**担当範囲**　チーム作品『CROSS X CROSSER』のボス戦を、通信なしで動く個人デモとして再構成しました。デモの行動選択、フェーズ移行、攻撃判定を担当し、実装と修正に生成AIを活用しました。製品版の戦闘・ボス・通信はチームメンバーが実装し、デモのグラフィックとアニメーションにはチームの素材を使っています。

## 2. 薬草の国の施設管理

6人で開発しているゲームから、施設の初期化、利用中の状態、退場時の処理を取り出し、C# で再構成しました。村と各施設のシーンを分ける設計を、ここでは同期的な処理で示しています。チームの非公開コードや Unity の非同期ロード、プレイヤーの瞬間移動処理は含みません。

### Unity で確認する

[PortfolioSampleDemo.unity](Assets/Scenes/PortfolioSampleDemo.unity) を開いて **Play** を押します。

1. **Run Full Demo** を押すと、浴場とサウナに客が入り、火の精霊が配置されます。浴場の温度は 36 から 40 に、サウナのゲージは 0.25 から 0.45 に上がり、続く熱量の更新で 0.55 になります。
2. サウナが満員のまま **Queue + Assign** を押します。案内できなかった客は列に残り、サウナの表示は `occ 1/1`、`wait 1/2` になります。
3. **Exit Scene** → **Enter Scene** の順に押します。浴場とサウナの利用人数・待ち人数がともに 0 になり、両方に `sessions=0` と表示されます。

### コンソールで確認する

リポジトリ直下で次のコマンドを実行します。

```sh
dotnet run --project samples/Yakchonara.PortfolioSample.Demo
dotnet test Yakchonara.PortfolioSample.sln
```

コンソールデモでは `[scene]` で入退場、`[ui]` で浴場の表示値、`[sauna]` で精霊を置いた直後の状態を確認できます。Unity の **Run Full Demo** では、その後に熱量をもう一度更新します。

### コードとテストの読みどころ

| 操作 | 実装上の判断 |
| --- | --- |
| 順番待ちの客を案内する | [FacilityBase](src/Yakchonara.PortfolioSample/Facility/FacilityBase.cs) は、先頭の客の席を確保できた時点で列から取り除きます。満員の場合や同じIDの客がすでに利用中の場合は、列の順番を保ちます。 |
| 施設を出る | [SceneFlowCoordinator](src/Yakchonara.PortfolioSample/SceneFlow/SceneFlowCoordinator.cs) から [AdditiveSceneContext](src/Yakchonara.PortfolioSample/SceneFlow/AdditiveSceneContext.cs) の `Cleanup` を呼びます。[浴場](src/Yakchonara.PortfolioSample/Facility/BathFacility.cs) と [サウナ](src/Yakchonara.PortfolioSample/Facility/SaunaFacility.cs) はそれぞれの利用セッションを消去してから、閉鎖を通知します。 |
| 精霊を配置する | サウナ側が熱量を更新し、共通処理が配置後の状態を1回通知します。[FacilityStatusBinder](src/Yakchonara.PortfolioSample/UI/FacilityStatusBinder.cs) は受け取ったスナップショットを表示用の値に変換します。 |

[回帰テスト](tests/Yakchonara.PortfolioSample.Tests/FacilityTests.cs) では、案内に失敗した後の順番、退場と再入場の前後に残るセッション数、精霊の配置と熱量の更新ごとの通知回数を検証しています。

**担当範囲**　チーム開発ではシーン遷移、施設の共通処理、共通UIの設計と実装を担当しました。温度と精霊の細部の実装や、公開サンプルの修正・テスト作成には生成AIを活用しました。

[担当箇所の記録（韓国語）](CONTRIBUTIONS.md) · [施設とUIの構成図（韓国語）](docs/ARCHITECTURE.md)
