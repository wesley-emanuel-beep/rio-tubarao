using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>
    /// Fluxo do jogo: menus, fase (abertura, jogo, pausa), resultado e derrota.
    /// Liga e desliga as telas, preenche os textos e reage aos eventos da fase.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow I;

        [System.Serializable]
        public class InputText
        {
            public PixelText text;
            [TextArea] public string desktop, touch;
        }

        [Header("Sistemas")]
        public InputRouter input;
        public HUDController hud;

        [Header("Mundo")]
        public GameObject world;
        public RiverHealth health;
        public CanoeController canoe;
        public ItemSpawner spawner;
        public SpriteRenderer banks;
        public GameObject dropZone;
        public GameObject rain;
        public Transform rescueRoot;
        public Transform effectsRoot;

        [Header("Telas")]
        public GameObject titleBackground;
        public GameObject menu;
        public GameObject phaseSelect;
        public GameObject howTo;
        public GameObject options;
        public UiButton soundButton;
        public Sprite soundOn, soundOff;
        public PhaseCard[] phaseCards;
        [Tooltip("Textos que mudam entre teclado e toque.")]
        public InputText[] inputTexts;

        [Header("Abertura da fase")]
        public GameObject intro;
        public PixelText introTitle, introObjective, introTimeText;
        public float introDuration = 4f;

        [Header("Pausa")]
        public GameObject pause;

        [Header("Resultado")]
        public GameObject results;
        public PixelText resultTitle;
        public SpriteRenderer[] resultStars;
        public Sprite starBig, starBigEmpty;
        [Tooltip("Saude, peixes, acertos, lixo que escapou, pontos.")]
        public PixelText[] resultValues;
        public PixelText lessonText;
        [Tooltip("PROXIMA / REPETIR / MENU")] public GameObject resultButtons;
        [Tooltip("MENU / AVALIAR (ultima fase)")] public GameObject finalButtons;
        public UiButton rateButton;

        [Header("Derrota")]
        public GameObject defeat;
        public PixelText defeatTip;

        [Header("Dados")]
        public PhaseData[] phases;
        [Tooltip("Link do formulario de avaliacao (vazio = botao AVALIAR desativado).")]
        public string formUrl = "";

        [Header("Prefabs")]
        public RescueTarget rescuePrefab;
        public SpriteAnim fxCollect, fxSplash, fxFishJump, fxRipple;
        public Rise popupPrefab;
        [Tooltip("Icone que voa do rio para a fila e da fila para a lixeira.")]
        public FlyIcon flyIcon;

        [Header("Icones dos avisos")]
        public Sprite iconAlert;
        public Sprite iconFish;

        enum State { Menu, Intro, Playing, Paused, Results }
        State state;
        PhaseData phase;
        public SortingSystem Sorting { get; private set; }
        readonly List<RescueTarget> rescues = new List<RescueTarget>();
        int score, fishSaved, fishLost, collected, escaped, wavesPassed;
        bool[] waveDone = new bool[0];
        float timeLeft, elapsed, rescueTimer, introTime, fullToastCd, emptyToastCd;
        bool relax, firstCollect, firstRescue;
        Coroutine resultsCo;

        public bool InWave
        {
            get
            {
                if (phase == null) return false;
                for (int w = 0; w < spawner.WavesStarted && w < waveDone.Length; w++) if (!waveDone[w]) return true;
                return false;
            }
        }

        bool Touch => input != null && input.TouchMode;
        Sprite TireIcon => phase != null && phase.tire != null ? phase.tire.icon : null;

        // inicio
        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            phases = phases.OrderBy(p => p.index).ToArray();
            health.Changed += (v, r) => hud.SetHealth(v);
        }

        void Start() => ShowMenu();

        void Update()
        {
            UiInput.Tick(input);
            switch (state)
            {
                case State.Intro:
                    introTime -= Time.deltaTime;
                    canoe.Tick(input, false);
                    if (introTime <= 0 || (introTime < introDuration - 1.4f && (input.PointerDown || input.Move != Vector2.zero || input.ActionHeld)))
                        BeginPlay();
                    break;
                case State.Playing:
                    TickPlaying();
                    break;
            }
            if (input.PausePressed && (state == State.Playing || state == State.Paused)) TogglePause();
        }

        /// <summary>Desliga tudo e liga so a tela pedida.</summary>
        void Show(GameObject screen, bool inPhase)
        {
            Time.timeScale = 1;
            if (resultsCo != null) { StopCoroutine(resultsCo); resultsCo = null; }
            ScreenFade.FadeIn();
            foreach (var go in new[] { menu, phaseSelect, howTo, options, intro, pause, results, defeat })
                go.SetActive(go == screen);
            titleBackground.SetActive(!inPhase);
            world.SetActive(inPhase);
            hud.gameObject.SetActive(inPhase);
            if (!inPhase)
            {
                state = State.Menu;
                ClearPhaseObjects();
            }
        }

        void ClearPhaseObjects()
        {
            rescues.Clear();
            foreach (Transform c in rescueRoot) Destroy(c.gameObject);
            foreach (Transform c in effectsRoot) Destroy(c.gameObject);
        }

        // menus
        public void ShowMenu()
        {
            Show(menu, false);
            RefreshSoundIcon();
            Sfx.Music("musica_menu");
        }

        public void ToggleSound()
        {
            Sfx.Muted = !Sfx.Muted;
            RefreshSoundIcon();
        }

        void RefreshSoundIcon() => soundButton.icon.sprite = Sfx.Muted ? soundOff : soundOn;

        static int Stars(int n) => PlayerPrefs.GetInt("estrelas_" + n, 0);
        static bool Unlocked(int n) => n <= 1 || Stars(n - 1) > 0;

        public void ShowPhaseSelect()
        {
            Show(phaseSelect, false);
            foreach (var card in phaseCards) card.Refresh(Unlocked(card.phase), Stars(card.phase));
        }

        public void ShowHowTo()
        {
            Show(howTo, false);
            ApplyInputTexts();
        }

        public void ShowOptions() => Show(options, false);

        void ApplyInputTexts()
        {
            foreach (var t in inputTexts) t.text.Set(Touch ? t.touch : t.desktop);
        }

        // fase
        public void StartPhase(int n)
        {
            phase = phases[Mathf.Clamp(n - 1, 0, phases.Length - 1)];
            Show(intro, true);
            ClearPhaseObjects();
            relax = PlayerPrefs.GetInt("relax", 0) == 1;
            score = fishSaved = fishLost = collected = escaped = wavesPassed = 0;
            waveDone = new bool[Mathf.Max(1, phase.waveTimes != null ? phase.waveTimes.Length : 0)];
            elapsed = 0;
            timeLeft = phase.duration;
            rescueTimer = phase.firstRescueAt;
            firstCollect = firstRescue = true;

            banks.sprite = phase.banks;
            dropZone.SetActive(phase.tire != null);
            rain.SetActive(phase.rain);
            Sorting = new SortingSystem();
            hud.Init(this, Touch);
            health.ResetHealth(50);
            canoe.ResetCanoe(phase.current);
            spawner.Begin(this, phase);
            hud.SetQueue(Sorting.queue, 0);
            UpdateHud();

            state = State.Intro;
            introTime = introDuration;
            introTitle.Set("FASE " + phase.index + " · " + phase.title);
            introObjective.Set(phase.Objective());
            introTimeText.Set(relax ? "MODO SEM PRESSÃO" : "TEMPO: " + (int)(phase.duration / 60) + " MIN");
            Juice.On(introTitle)?.PopIn(0.35f);
            Sfx.Music(phase.rain ? "musica_chuva" : "musica_rio");
        }

        public void RestartPhase() => StartPhase(phase.index);
        public void NextPhase() => StartPhase(phase.index + 1);
        public void OpenForm()
        {
            if (!string.IsNullOrEmpty(formUrl)) Application.OpenURL(formUrl);
        }

        void BeginPlay()
        {
            intro.SetActive(false);
            state = State.Playing;
            if (phase.index == 1)
                hud.Toast(Touch ? "ARRASTE NA ESQUERDA PARA REMAR" : "REME COM WASD OU AS SETAS",
                          "ENCOSTE NO LIXO PARA RECOLHER", Pal.Gold);
            else if (phase.bueiros && !phase.rain)
                hud.Toast("OS BUEIROS DESPEJAM O LIXO DA RUA", "FIQUE DE OLHO NA MURETA", Pal.Gold);
            else if (phase.rain)
                hud.Toast("A CHUVA ACELERA A CORRENTEZA", "LEVE O PNEU ATÉ O PÍER", Pal.Gold);
        }

        void TickPlaying()
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            if (!relax) timeLeft -= dt;
            fullToastCd -= dt;
            emptyToastCd -= dt;

            canoe.current = spawner.Current;
            canoe.Tick(input, true);
            spawner.Tick();
            if (input.SortPressed >= 0) SortInto(input.SortPressed);

            // peixes presos
            rescueTimer -= dt;
            if (rescueTimer <= 0)
            {
                rescueTimer = phase.rescueInterval * Random.Range(0.8f, 1.2f);
                if (rescues.Count < phase.maxTrapped) SpawnRescue();
            }
            bool near = false;
            for (int i = rescues.Count - 1; i >= 0; i--)
            {
                var r = rescues[i];
                var p = r.pos;
                int res = r.Tick(canoe, input.ActionHeld);
                if (res == 0)
                {
                    near |= r.near;
                    continue;
                }
                rescues.RemoveAt(i);
                if (res > 0) OnRescued(p);
                else OnFishLost(p);
            }
            hud.SetActionVisible(near);

            // ondas da chuva
            for (int w = 0; w < spawner.WavesStarted && w < waveDone.Length; w++)
            {
                if (waveDone[w] || !spawner.WaveCleared(w)) continue;
                waveDone[w] = true;
                wavesPassed++;
                hud.Toast("ONDA SUPERADA! " + wavesPassed + "/" + phase.waveGoal, "A ÁGUA DA CHUVA LEVA O LIXO DA RUA AO RIO", Pal.Green);
                Sfx.Play("onda_fim");
            }

            UpdateHud();

            bool goal = Sorting.correct >= phase.sortGoal && fishSaved >= phase.rescueGoal && wavesPassed >= phase.waveGoal;
            if (goal && health.Value > phase.minHealthAtEnd) { ShowResults(); return; }
            if (health.Value <= 0) { ShowDefeat(false); return; }
            if (!relax && timeLeft <= 0) ShowDefeat(true);
        }

        void UpdateHud()
        {
            string obj = phase.waveGoal > 0
                ? "ONDAS " + wavesPassed + "/" + phase.waveGoal
                : "SEPARADOS " + Mathf.Min(Sorting.correct, phase.sortGoal) + "/" + phase.sortGoal;
            hud.SetObjective(obj);
            hud.SetStats(Mathf.Min(fishSaved, phase.rescueGoal), phase.rescueGoal, score, timeLeft, !relax);
        }

        void SpawnRescue()
        {
            for (int tries = 0; tries < 30; tries++)
            {
                var p = new Vector2(Random.Range(80f, 290f), Random.Range(62f, 140f));
                if (Vector2.Distance(p, canoe.pos) < 60) continue;
                if (rescues.Any(r => Vector2.Distance(r.pos, p) < 50)) continue;
                var t = Instantiate(rescuePrefab, rescueRoot);
                t.Init(p, Touch);
                rescues.Add(t);
                Sfx.Play("alerta");
                if (firstRescue)
                {
                    firstRescue = false;
                    hud.Toast("UM PEIXE ESTÁ PRESO NUMA REDE!",
                              Touch ? "CHEGUE PERTO E SEGURE O BOTÃO" : "CHEGUE PERTO E SEGURE ESPAÇO", Pal.Red, iconAlert, true);
                }
                return;
            }
        }

        // efeitos
        void Fx(SpriteAnim prefab, Vector2 at)
        {
            if (prefab == null) return;
            var fx = Instantiate(prefab, effectsRoot);
            Px.Place(fx.transform, at.x, at.y);
        }

        void Fly(Sprite icon, Vector2 from, Vector2 to, float dur, System.Action arrive, float arc)
        {
            if (flyIcon == null || icon == null) { arrive?.Invoke(); return; }
            var f = Instantiate(flyIcon, effectsRoot);
            f.Launch(icon, from, to, dur, arrive, arc);
        }

        /// <summary>Congela o jogo por um instante (impacto).</summary>
        void HitStop(float seconds)
        {
            if (state != State.Playing) return;
            StartCoroutine(HitStopCo(seconds));
        }

        System.Collections.IEnumerator HitStopCo(float seconds)
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(seconds);
            if (state == State.Playing) Time.timeScale = 1;
        }

        void Popup(Vector2 at, string s, Color c)
        {
            var p = Instantiate(popupPrefab, effectsRoot);
            p.Show(new Vector2(at.x, at.y - 20), s, c);
        }

        // eventos
        void AddScore(int pts, Vector2 at)
        {
            if (pts <= 0) return;
            score += pts;
            Popup(at, "+" + pts, Pal.Gold);
        }

        public void OnCollected(FloatingItem it)
        {
            Sorting.Take(it.data);
            collected++;
            CollectTriggers();
            health.Add(2);
            AddScore(10, it.pos);
            Fx(fxCollect, it.pos);
            Sfx.Play("coleta");
            hud.SetQueue(Sorting.queue, Sorting.combo);
            int slot = Sorting.queue.Count - 1;
            hud.HoldQueueIcon(slot);
            Fly(it.data.icon, it.pos, hud.QueueSlotPx(slot), 0.4f, () => hud.LandQueueIcon(slot), 30);
            Juice.On(canoe.body)?.Punch(0.15f, 0.18f);
            if (firstCollect)
            {
                firstCollect = false;
                hud.Toast(Touch ? "TOQUE NA LIXEIRA CERTA" : "APERTE 1, 2 OU 3 PARA SEPARAR",
                          "O PRIMEIRO DA FILA VAI PARA A LIXEIRA", Pal.Gold, it.data.icon, true);
            }
            if (!string.IsNullOrEmpty(it.data.secretTitle))
            {
                AddScore(it.data.secretBonus, it.pos + new Vector2(0, -10));
                hud.Toast(it.data.secretTitle, it.data.secretLine, Pal.Gold, it.data.icon, true);
                Sfx.Play("combo");
                ScreenFade.FlashWhite(0.3f, 0.12f);
                HitStop(0.12f);
            }
        }

        void CollectTriggers()
        {
            if (phase.rescueEveryCollected > 0 && collected % phase.rescueEveryCollected == 0 && rescues.Count < phase.maxTrapped)
            {
                SpawnRescue();
                rescueTimer = phase.rescueInterval * Random.Range(0.8f, 1.2f);
            }
            if (phase.surgeEveryCollected > 0 && collected % phase.surgeEveryCollected == 0) spawner.Surge();
        }

        public void OnQueueFull()
        {
            if (fullToastCd > 0) return;
            fullToastCd = 4;
            hud.Toast("A FILA ESTÁ CHEIA!", "SEPARE O LIXO PARA PEGAR MAIS", Pal.Orange, null, true);
            Sfx.Play("erro", 0.4f);
        }

        public void OnEscaped(FloatingItem it)
        {
            escaped++;
            health.Add(-4, "escapou");
            Popup(new Vector2(14, it.pos.y), "-4", Pal.Red);
            Sfx.Play("escapou", 0.5f);
            hud.FlashEdge();
            CameraShake.Shake(1.5f, 0.2f);
        }

        public void OnTireHooked(FloatingItem it)
        {
            collected++;
            health.Add(2);
            AddScore(10, it.pos);
            Sfx.Play("coleta");
            Juice.On(canoe.body)?.Punch(-0.2f, 0.25f);
            CameraShake.Shake(1, 0.15f);
            hud.Toast("PNEU NO REBOQUE!", "LEVE ATÉ A MARCA NO PÍER", Pal.Gold, TireIcon, true);
        }

        public void OnTireDelivered(Vector2 at)
        {
            AddScore(80, at);
            Fx(fxSplash, at);
            Sfx.Play("acerto");
            CameraShake.Shake(2, 0.25f);
            ScreenFade.FlashWhite(0.3f, 0.12f);
            hud.Toast("PNEU ENTREGUE NO PÍER!", "PNEU VOLTA AO FABRICANTE PELA LOGÍSTICA REVERSA.", Pal.Gold, TireIcon, true);
        }

        public void OnWaveStart(int w)
        {
            hud.Toast("ONDA DE LIXO " + (w + 1) + "/" + phase.waveGoal + "!", "A CHUVA ARRASTOU O LIXO DA RUA", Pal.Red, null, true);
            Sfx.Play("onda");
            CameraShake.Shake(3, 0.45f);
        }

        /// <summary>Separa o primeiro da fila na lixeira k (0 reciclavel, 1 organico, 2 rejeito).</summary>
        public void SortInto(int k)
        {
            if (state != State.Playing) return;
            var r = Sorting.Sort((Bin)k);
            if (r == null)
            {
                if (emptyToastCd <= 0)
                {
                    emptyToastCd = 3;
                    hud.Toast("A FILA ESTÁ VAZIA", "RECOLHA O LIXO DO RIO PRIMEIRO", Pal.T2, null, true);
                }
                return;
            }
            var (item, ok, pts) = r.Value;
            hud.ReleaseAllIcons();
            if (ok)
            {
                int bin = k;
                Fly(item.icon, hud.QueueSlotPx(0), hud.BinPx(k), 0.2f, () => hud.BinCatch(bin), 14);
                health.Add(3);
                AddScore(pts, canoe.pos);
                hud.BinFeedback(k, true);
                hud.Toast(item.displayName + " → " + ItemData.BinName(item.bin), item.phrase, ItemData.BinColor(item.bin), item.icon, true);
                Sfx.Play(Sorting.combo >= 5 ? "combo" : "acerto");
            }
            else
            {
                health.Add(-2, "erro");
                hud.BinFeedback(k, false);
                hud.HintBin((int)item.bin);
                CameraShake.Shake(2, 0.22f);
                hud.Toast("QUASE! " + item.displayName + " VAI NO " + ItemData.BinName(item.bin), "A LIXEIRA CERTA ESTÁ PISCANDO", Pal.Red, item.icon, true);
                Sfx.Play("erro");
            }
            hud.SetQueue(Sorting.queue, Sorting.combo);
        }

        void OnRescued(Vector2 at)
        {
            fishSaved++;
            health.Add(8);
            AddScore(100, at);
            Fx(fxFishJump, at + new Vector2(0, -6));
            Fx(fxSplash, at + new Vector2(0, 2));
            Sfx.Play("resgate");
            HitStop(0.08f);
            CameraShake.Shake(2, 0.3f);
            ScreenFade.FlashWhite(0.35f, 0.14f);
            hud.Toast("PEIXE SALVO!", "REDE ABANDONADA CONTINUA PRENDENDO PEIXES.", Pal.Green, iconFish, true);
        }

        void OnFishLost(Vector2 at)
        {
            fishLost++;
            health.Add(-10, "peixe");
            Fx(fxRipple, at);
            Popup(at, "-10", Pal.Red);
            Sfx.Play("perdeu");
            CameraShake.Shake(2.5f, 0.3f);
            hud.Toast("UM PEIXE SE PERDEU...", "SOLTE OS PEIXES ANTES DO ALERTA PISCAR", Pal.Red, null, true);
        }

        // pausa e fim
        public void TogglePause()
        {
            if (state == State.Playing)
            {
                state = State.Paused;
                Time.timeScale = 0;
                hud.SetToastVisible(false);
                pause.SetActive(true);
            }
            else if (state == State.Paused)
            {
                state = State.Playing;
                Time.timeScale = 1;
                pause.SetActive(false);
                hud.SetToastVisible(true);
            }
        }

        void ShowResults()
        {
            state = State.Results;
            hud.SetToastVisible(false);
            Time.timeScale = 0;
            int stars = 1;
            if (health.Value >= 70) stars = 2;
            if (health.Value >= 85 && fishLost == 0) stars = 3;
            if (stars > Stars(phase.index)) PlayerPrefs.SetInt("estrelas_" + phase.index, stars);
            PlayerPrefs.Save();
            Sfx.Play("vitoria");

            bool last = phase.index >= phases.Length;
            resultTitle.Set(last ? "VOCÊ LIMPOU O RIO TUBARÃO!" : "FASE CONCLUÍDA!");
            for (int s = 0; s < resultStars.Length; s++) resultStars[s].sprite = starBigEmpty;
            resultValues[0].Set(Mathf.RoundToInt(health.Value) + "%");
            resultValues[1].Set(fishSaved + (fishLost > 0 ? " (" + fishLost + (fishLost == 1 ? " PERDIDO)" : " PERDIDOS)") : ""));
            resultValues[2].Set(Sorting.correct + "/" + (Sorting.correct + Sorting.wrong));
            resultValues[3].Set(escaped.ToString());
            resultValues[4].Set(score.ToString());
            lessonText.Set(phase.lesson);
            resultButtons.SetActive(!last);
            finalButtons.SetActive(last);
            results.SetActive(true);
            rateButton.SetInteractable(!string.IsNullOrEmpty(formUrl));
            ScreenFade.FlashWhite(0.4f, 0.2f);
            resultsCo = StartCoroutine(ResultsReveal(stars, score));
        }

        System.Collections.IEnumerator ResultsReveal(int stars, int finalScore)
        {
            var pts = resultValues[4];
            pts.Set("0");
            yield return new WaitForSecondsRealtime(0.35f);
            for (int s = 0; s < resultStars.Length && s < stars; s++)
            {
                resultStars[s].sprite = starBig;
                Juice.On(resultStars[s])?.PopIn(0.3f);
                Sfx.Play(s == stars - 1 ? "combo" : "acerto");
                yield return new WaitForSecondsRealtime(0.32f);
            }
            float t = 0, dur = 0.8f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float e = 1 - (1 - Mathf.Clamp01(t / dur)) * (1 - Mathf.Clamp01(t / dur));
                pts.Set(Mathf.RoundToInt(finalScore * e).ToString());
                yield return null;
            }
            pts.Set(finalScore.ToString());
            Juice.On(pts)?.Punch(0.3f, 0.3f);
            resultsCo = null;
        }

        void ShowDefeat(bool timeUp)
        {
            state = State.Results;
            hud.SetToastVisible(false);
            Time.timeScale = 0;
            Sfx.Play("derrota");
            CameraShake.Shake(3, 0.4f);
            string tip;
            var worst = health.losses.OrderByDescending(kv => kv.Value).FirstOrDefault();
            if (timeUp) tip = "O TEMPO ACABOU. TENTE O MODO SEM PRESSÃO NAS OPÇÕES.";
            else if (worst.Key == "escapou") tip = "MUITO LIXO ESCAPOU: PEGUE O LIXO ANTES DA BORDA ESQUERDA.";
            else if (worst.Key == "peixe") tip = "PEIXES SE PERDERAM: SOLTE-OS ANTES DO ALERTA PISCAR.";
            else tip = "ERROS DE SEPARAÇÃO CUSTARAM SAÚDE: OLHE O NOME DA LIXEIRA.";
            defeatTip.Set(tip);
            defeat.SetActive(true);
        }
    }
}
