using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// TextMeshPro の幅を、設定した最大幅まではテキストに合わせて伸ばし、
    /// 最大幅を超えた時点で幅を固定して Auto Size（文字の自動縮小）へ切り替える。
    ///
    /// ・最大幅に収まる間
    ///   ContentSizeFitter の Horizontal Fit = Preferred Size、Auto Size = OFF。
    ///   フォントサイズは TMP の Font Size のままで、幅がテキストに追従して伸び縮みする。
    ///
    /// ・最大幅に収まらない間
    ///   Horizontal Fit = Unconstrained にして幅を最大幅へ固定し、Auto Size = ON。
    ///   幅が決まったので、入り切らない分は文字サイズが縮んで収まる。
    ///
    /// フォントサイズはこのコンポーネントでは持たず、TMP 側の設定をそのまま使う。
    /// 基準サイズ＝Font Size（Auto Size 中は Auto Size Max）、縮小の下限＝Auto Size Min。
    ///
    /// Vertical Fit は一切触らないので、高さの扱いは ContentSizeFitter 側の設定がそのまま効く。
    ///
    /// 判定に使う幅は TMP の preferredWidth（＝折り返しなしでテキストが要求する幅）で、
    /// 現在の RectTransform の幅には依存しない。切り替えた結果が次の判定に影響しないので、
    /// 境界でモードが往復してちらつくことはない。
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(ContentSizeFitter))]
    public sealed class TextMaxWidthAutoSize : MonoBehaviour
    {
        [Header("幅")]
        [Tooltip("幅を伸ばす上限。テキストがこの幅に収まらなくなった時点で Auto Size へ切り替える")]
        [SerializeField] float maxWidth = 400f;

        [Tooltip("幅の比較に使う許容誤差。1px 未満のはみ出しで切り替わらないようにする")]
        [SerializeField] float widthTolerance = 0.5f;

        ContentSizeFitter _fitter;
        TMP_Text _text;
        RectTransform _rect;

        /// <summary>基準サイズ。TMP から読み取った値を保持する</summary>
        float _baseFontSize;

        /// <summary>いま最大幅に張り付いて Auto Size 側に切り替わっているか</summary>
        bool _clamped;

        /// <summary>最大幅に収まらず Auto Size へ切り替わっているか</summary>
        public bool IsClamped => _clamped;

        /// <summary>幅可変のときに使う基準サイズ。TMP から読み取った値</summary>
        public float BaseFontSize => _baseFontSize;

        /// <summary>幅の上限。実行中に変えても次の更新で反映される</summary>
        public float MaxWidth
        {
            get => maxWidth;
            set => maxWidth = Mathf.Max(1f, value);
        }

        void Awake()
        {
            Cache();
            ReadBaseFontSize();
        }

        void OnEnable()
        {
            Cache();
            ReadBaseFontSize();

            // Auto Size を ON で作ってある場合、fontSize には縮小後の値が残っている。
            // 切り替え済み扱いで始めれば、幅可変へ入る時に基準サイズへ戻す経路を必ず通る
            _clamped = _text != null && _text.enableAutoSizing;

            Apply();
        }

        void OnValidate()
        {
            maxWidth = Mathf.Max(1f, maxWidth);
            widthTolerance = Mathf.Max(0f, widthTolerance);

            Cache();
        }

        // Canvas のレイアウト再構築は LateUpdate の後なので、ここで変えれば同じフレームに反映される
        void LateUpdate() => Apply();

        void Cache()
        {
            if (_fitter == null) _fitter = GetComponent<ContentSizeFitter>();
            if (_rect == null) _rect = GetComponent<RectTransform>();

            if (_text == null)
            {
                _text = GetComponent<TMP_Text>();

                if (_text == null)
                {
                    Debug.LogError(
                        $"[{nameof(TextMaxWidthAutoSize)}] 同じ GameObject に TMP_Text が必要", this);
                }
            }
        }

        /// <summary>
        /// 基準サイズを TMP から読む。
        /// Auto Size 中の fontSize は縮小後の値に書き換わっているので、そのときは Auto Size Max を見る。
        /// どちらの状態でも「インスペクターに出ている値」が基準になる。
        /// </summary>
        void ReadBaseFontSize()
        {
            if (_text == null) return;

            var size = _text.enableAutoSizing ? _text.fontSizeMax : _text.fontSize;
            if (size > 0f) _baseFontSize = size;
        }

        /// <summary>現在のテキストを測って、幅可変と Auto Size のどちらに入るかを決めて適用する</summary>
        void Apply()
        {
            if (_text == null || _fitter == null || _rect == null) return;

            // ContentSizeFitter と同じ計算経路で測る。LayoutElement の上書きがあればそれも効く
            var preferredWidth = LayoutUtility.GetPreferredWidth(_rect);

            if (preferredWidth > maxWidth + widthTolerance)
            {
                EnterClamped();
            }
            else
            {
                EnterExpanding();
            }
        }

        /// <summary>最大幅に収まる状態。幅をテキストに追従させ、フォントサイズは基準のまま</summary>
        void EnterExpanding()
        {
            if (_clamped)
            {
                // Auto Size 中に TMP が fontSize を縮小後の値へ書き換えているので、基準へ戻す
                _text.enableAutoSizing = false;
                _text.fontSize = _baseFontSize;
                _clamped = false;
            }
            else
            {
                _text.enableAutoSizing = false;

                // 幅可変の間は TMP の Font Size がそのまま基準。
                // インスペクターで変えればそれが次の基準になる
                ReadBaseFontSize();
            }

            _fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>最大幅に収まらない状態。幅を最大幅で固定して、文字を縮めて収める</summary>
        void EnterClamped()
        {
            if (!_clamped)
            {
                // 幅可変のときに読み取っていた Font Size を、Auto Size の上限として引き継ぐ
                _text.fontSizeMax = _baseFontSize;
                _clamped = true;
            }
            else
            {
                // Auto Size 中は Auto Size Max がそのまま基準。
                // 縮小の下限は TMP の Auto Size Min をそのまま使うので、ここでは触らない
                ReadBaseFontSize();
            }

            // 幅は自分で決めるので、ContentSizeFitter には横方向から手を引いてもらう
            _fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            _text.enableAutoSizing = true;

            // RectTransform の幅設定はセッター側で差分を見てくれないので、ここで差分を見る
            if (Mathf.Abs(_rect.rect.width - maxWidth) > widthTolerance)
            {
                _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, maxWidth);
            }
        }

        void OnDrawGizmos()
        {
            DrawMaxWidthGizmo();
        }



        /// <summary>最大幅の枠と、上限の位置を示す縦線を描く</summary>
        void DrawMaxWidthGizmo()
        {
            if (_rect == null) _rect = GetComponent<RectTransform>();
            if (_rect == null) return;

            var rect = _rect.rect;

            // RectTransform.rect はピボットを原点とした座標なので、最大幅の枠も同じ基準で作る
            var centerX = (0.5f - _rect.pivot.x) * maxWidth;
            var height = Mathf.Max(rect.height, 1f);

            var previousMatrix = Gizmos.matrix;
            var previousColor = Gizmos.color;

            Gizmos.matrix = _rect.localToWorldMatrix;

            // 最大幅に達していれば色を変えて、Auto Size 側に入っていることが分かるようにする
            Gizmos.color = _clamped
                ? new Color(1f, 0.45f, 0.2f)
                : new Color(0.25f, 0.85f, 1f);

            Gizmos.DrawWireCube(
                new Vector3(centerX, rect.center.y, 0f),
                new Vector3(maxWidth, height, 0f));

            // 上限の位置は枠から少し伸ばして目立たせる
            var edgeX = centerX + maxWidth * 0.5f;
            var overhang = height * 0.15f;

            Gizmos.DrawLine(
                new Vector3(edgeX, rect.yMin - overhang, 0f),
                new Vector3(edgeX, rect.yMax + overhang, 0f));

            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}
