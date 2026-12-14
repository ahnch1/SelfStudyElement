using SelfStudy.Core.Hanja;
using SelfStudy.Core.Records;
using SelfStudy.Core.Vocab;

namespace SelfStudy.Windows.Shell;

/// <summary>
/// exe 옆 폴더 구성
///   reference\ 참고 자료 (빌드 때 솔루션 루트의 reference 복사). kice_dict.json = 단어장 (KICE 기초 어휘), hanja.json = 한자 사전
///   log\       기록 (실행 중 생성). study.json = 학습 진행 · 오답 노트, error.log = 오류 기록
///   bgm\       배경 음악 (빌드 때 assets/bgm 복사)
/// </summary>
public static class AppPaths
{
    public static string BaseDir => AppContext.BaseDirectory;
    public static string ReferenceDir => Path.Combine(BaseDir, "reference");
    public static string LogDir => Path.Combine(BaseDir, "log");
    /// <summary>예전 버전의 학습 기록 폴더 (log 로 옮겨 옴)</summary>
    public static string LegacyRecordDir => Path.Combine(BaseDir, "records");
    public static string BgmDir => Path.Combine(BaseDir, "bgm");

    public static string WordsPath => Path.Combine(ReferenceDir, WordBook.FileName);
    public static string HanjaPath => Path.Combine(ReferenceDir, HanjaDictionary.FileName);
    public static string RecordPath => Path.Combine(LogDir, RecordStore.FileName);
    public static string LegacyRecordPath => Path.Combine(LegacyRecordDir, RecordStore.FileName);
}
