using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Autodesk.AutoCAD.ApplicationServices;

namespace CadAiAssistant
{
    public static class CadExecutor
    {
        public static bool ExecuteLisp(string lispCode, out string errorMessage, bool zoomToExtents = true)
        {
            string unusedStatus;
            return ExecuteLisp(lispCode, out errorMessage, out unusedStatus, zoomToExtents);
        }

        public static bool ExecuteLisp(string lispCode, out string errorMessage, out string statusFilePath, bool zoomToExtents = true)
        {
            errorMessage = string.Empty;
            statusFilePath = string.Empty;
            if (string.IsNullOrWhiteSpace(lispCode))
            {
                errorMessage = "LISP code is empty.";
                return false;
            }

            string sanitizedCode = SanitizeLisp(lispCode);
            string validationError;
            if (!ValidateLisp(sanitizedCode, out validationError))
            {
                errorMessage = "AutoLISP Syntax Validation Failed: " + validationError;
                return false;
            }

            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active AutoCAD drawing found.";
                return false;
            }

            try
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "CadAiAssistant");
                if (!Directory.Exists(tempDir))
                {
                    Directory.CreateDirectory(tempDir);
                }

                long stamp = DateTime.Now.Ticks;
                string lspPath = Path.Combine(tempDir, "cad_ai_run_" + stamp + ".lsp");
                statusFilePath = Path.Combine(tempDir, "cad_ai_status_" + stamp + ".txt");

                string officeBlocksDir = (ConfigManager.Current?.OfficeBlocksPath ?? string.Empty).Replace("\\", "/").TrimEnd('/');
                string escapedBlocksDir = officeBlocksDir.Replace("\"", "\\\"");
                string escapedStatusPath = statusFilePath.Replace("\\", "/").Replace("\"", "\\\"");

                var sb = new StringBuilder();
                // 1. Safe environment setup, 1-Click UNDO group & Ultra-Fast Graphics Tuning
                sb.AppendLine("(vl-load-com)");
                sb.AppendLine("(setvar \"CMDECHO\" 0)");
                sb.AppendLine("(setvar \"CMDDIA\" 0)");
                sb.AppendLine("(setvar \"FILEDIA\" 0)");
                sb.AppendLine("(setvar \"ATTREQ\" 0)");
                sb.AppendLine("(setvar \"ATTDIA\" 0)");
                sb.AppendLine("(setvar \"EXPERT\" 5)"); // Suppress all confirmation prompts
                sb.AppendLine("(setvar \"HPBOUND\" 1)");
                sb.AppendLine("(setvar \"OSMODE\" 0)"); // Disable object snaps so coordinate points are exact
                sb.AppendLine("(setvar \"REGENMODE\" 0)"); // Suppress viewport redraw during entity creation
                sb.AppendLine("(setvar \"DRAGMODE\" 0)"); // Disable drag calculations
                sb.AppendLine("(setvar \"HIGHLIGHT\" 0)"); // Disable object highlighting
                sb.AppendLine("(setvar \"DIMSCALE\" 1.0)");
                sb.AppendLine("(setvar \"DIMTXT\" 0.25)");

                // Begin single UNDO group so the entire AI execution can be undone in 1 step
                sb.AppendLine("(setq cad_ai_undo_active (= (logand (getvar \"UNDOCTL\") 1) 1))");
                sb.AppendLine("(if cad_ai_undo_active (command \"_UNDO\" \"_BE\"))");

                // Measure baseline entity count for AgentCAD Audit Loop & initialize status bridge
                sb.AppendLine("(setq cad_ai_before (if (ssget \"_X\") (sslength (ssget \"_X\")) 0))");
                sb.AppendLine("(setq cad_ai_err \"\")");
                sb.AppendLine(string.Format("(setq cad_ai_blocks_dir \"{0}\")", escapedBlocksDir));
                sb.AppendLine(string.Format("(setq cad_ai_status_file \"{0}\")", escapedStatusPath));
                sb.AppendLine("(defun cad:write-status (msg / f) (if (and cad_ai_status_file (/= cad_ai_status_file \"\")) (progn (setq f (open cad_ai_status_file \"w\")) (if f (progn (write-line msg f) (close f))))))");

                // 2. High-Performance AutoCAD Helper Subroutines & Office Blocks
                sb.AppendLine(";; === CAD AI HIGH-PERFORMANCE PARAMETRIC LIBRARY ===");
                sb.AppendLine("(defun ai:layer (name col)");
                sb.AppendLine("  (if (not (tblsearch \"LAYER\" name))");
                sb.AppendLine("    (command \"_-LAYER\" \"_M\" name \"_C\" col \"\" \"\")");
                sb.AppendLine("    (command \"_-LAYER\" \"_S\" name \"\")");
                sb.AppendLine("  )");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:line (p1 p2 lay) (ai:layer lay 7) (command \"_LINE\" p1 p2 \"\"))");
                sb.AppendLine("(defun ai:rect (p1 p2 lay) (ai:layer lay 7) (command \"_RECTANG\" p1 p2))");
                sb.AppendLine("(defun ai:column (center w l)");
                sb.AppendLine("  (ai:layer \"S-COLS\" 1)");
                sb.AppendLine("  (setq hw (/ w 2.0) hl (/ l 2.0) cx (car center) cy (cadr center))");
                sb.AppendLine("  (command \"_RECTANG\" (list (- cx hw) (- cy hl)) (list (+ cx hw) (+ cy hl)))");
                sb.AppendLine("  (command \"_SOLID\" (list (- cx hw) (- cy hl)) (list (+ cx hw) (- cy hl)) (list (+ cx hw) (+ cy hl)) (list (- cx hw) (+ cy hl)) \"\")");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:door (hinge tip w)");
                sb.AppendLine("  (ai:layer \"A-DOOR\" 3)");
                sb.AppendLine("  (command \"_LINE\" hinge tip \"\")");
                sb.AppendLine("  (command \"_ARC\" \"_C\" hinge tip \"_A\" 90)");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:window (p1 p2) (ai:layer \"A-GLAZ\" 4) (command \"_LINE\" p1 p2 \"\"))");
                sb.AppendLine("(defun ai:room-label (pt name area)");
                sb.AppendLine("  (ai:layer \"A-ANNO-TEXT\" 3)");
                sb.AppendLine("  (command \"_TEXT\" \"_J\" \"_MC\" pt 0.30 0 name)");
                sb.AppendLine("  (if area (command \"_TEXT\" \"_J\" \"_MC\" (list (car pt) (- (cadr pt) 0.45)) 0.22 0 (strcat (rtos area 2 1) \" m2\")))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:troffer (pt)");
                sb.AppendLine("  (ai:layer \"E-LITE\" 2)");
                sb.AppendLine("  (command \"_RECTANG\" (list (- (car pt) 0.3) (- (cadr pt) 0.3)) (list (+ (car pt) 0.3) (+ (cadr pt) 0.3)))");
                sb.AppendLine("  (command \"_LINE\" (list (- (car pt) 0.3) (- (cadr pt) 0.3)) (list (+ (car pt) 0.3) (+ (cadr pt) 0.3)) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- (car pt) 0.3) (+ (cadr pt) 0.3)) (list (+ (car pt) 0.3) (- (cadr pt) 0.3)) \"\")");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:socket (pt)");
                sb.AppendLine("  (ai:layer \"E-POWR\" 1)");
                sb.AppendLine("  (command \"_CIRCLE\" pt 0.15)");
                sb.AppendLine("  (command \"_LINE\" (list (- (car pt) 0.08) (+ (cadr pt) 0.15)) (list (- (car pt) 0.08) (+ (cadr pt) 0.25)) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (+ (car pt) 0.08) (+ (cadr pt) 0.15)) (list (+ (car pt) 0.08) (+ (cadr pt) 0.25)) \"\")");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:switch (pt)");
                sb.AppendLine("  (ai:layer \"E-LITE\" 2)");
                sb.AppendLine("  (command \"_CIRCLE\" pt 0.10)");
                sb.AppendLine("  (command \"_LINE\" (list (car pt) (+ (cadr pt) 0.10)) (list (+ (car pt) 0.15) (+ (cadr pt) 0.20)) \"\")");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:mdb (pt)");
                sb.AppendLine("  (ai:layer \"E-PANEL\" 6)");
                sb.AppendLine("  (command \"_RECTANG\" (list (- (car pt) 0.40) (- (cadr pt) 0.10)) (list (+ (car pt) 0.40) (+ (cadr pt) 0.10)))");
                sb.AppendLine("  (command \"_TEXT\" \"_J\" \"_MC\" pt 0.12 0 \"MDB\")");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:conduit (p1 p2) (ai:layer \"E-CONDUIT\" 4) (command \"_LINE\" p1 p2 \"\"))");
                sb.AppendLine("(defun ai:dim (p1 p2 pos) (ai:layer \"A-ANNO-DIMS\" 1) (command \"_DIMLINEAR\" p1 p2 pos))");
                sb.AppendLine("(defun ai:erase-all () (if (ssget \"_X\") (command \"_ERASE\" (ssget \"_X\") \"\")))");
                sb.AppendLine("(defun ai:insert-block (bname pt scl rot lay / fpath)");
                sb.AppendLine("  (if lay (ai:layer lay 7))");
                sb.AppendLine("  (cond");
                sb.AppendLine("    ((tblsearch \"BLOCK\" bname) (command \"_-INSERT\" bname pt scl scl rot))");
                sb.AppendLine("    ((and (/= cad_ai_blocks_dir \"\") (setq fpath (findfile (strcat cad_ai_blocks_dir \"/\" bname \".dwg\"))))");
                sb.AppendLine("     (command \"_-INSERT\" fpath pt scl scl rot))");
                sb.AppendLine("    (T (ai:troffer pt))");
                sb.AppendLine("  )");
                sb.AppendLine(")");
                sb.AppendLine(";; === IEC 60617 INDUSTRIAL ELECTRICAL & LADDER SCHEMATIC LIBRARY ===");
                sb.AppendLine("(defun ai:wire (p1 p2 wtag / mx my)");
                sb.AppendLine("  (ai:layer \"WIRES\" 2)");
                sb.AppendLine("  (command \"_LINE\" p1 p2 \"\")");
                sb.AppendLine("  (if (and wtag (/= wtag \"\"))");
                sb.AppendLine("    (progn");
                sb.AppendLine("      (setq mx (/ (+ (car p1) (car p2)) 2.0) my (/ (+ (cadr p1) (cadr p2)) 2.0))");
                sb.AppendLine("      (ai:layer \"WIRENO\" 3)");
                sb.AppendLine("      (command \"_TEXT\" \"_J\" \"_MC\" (list mx (+ my 0.4)) 0.35 0 wtag)");
                sb.AppendLine("    )");
                sb.AppendLine("  )");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:iec-cb (pt scl lbl / cx cy s)");
                sb.AppendLine("  (setq s (if scl scl 1.0) cx (car pt) cy (cadr pt))");
                sb.AppendLine("  (ai:layer \"E-SYM-IEC\" 4)");
                sb.AppendLine("  (command \"_LINE\" (list cx (+ cy (* 7.0 s))) (list cx (+ cy (* 3.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 3.0 s)) (+ cy (* 3.0 s))) (list (+ cx (* 3.0 s)) (+ cy (* 3.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 3.0 s)) (- cy (* 3.0 s))) (list (+ cx (* 3.0 s)) (- cy (* 3.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list cx (- cy (* 3.0 s))) (list cx (- cy (* 7.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 2.5 s)) (+ cy (* 2.5 s))) (list (+ cx (* 2.5 s)) (- cy (* 2.5 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 3.0 s)) (+ cy (* 4.0 s))) (list (+ cx (* 3.0 s)) (+ cy (* 4.0 s))) \"\")");
                sb.AppendLine("  (if (and lbl (/= lbl \"\")) (progn (ai:layer \"E-TEXT\" 7) (command \"_TEXT\" (list (+ cx (* 4.5 s)) cy) (* 2.2 s) 0 lbl)))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:iec-contactor (pt scl lbl / cx cy s)");
                sb.AppendLine("  (setq s (if scl scl 1.0) cx (car pt) cy (cadr pt))");
                sb.AppendLine("  (ai:layer \"E-SYM-IEC\" 4)");
                sb.AppendLine("  (command \"_LINE\" (list cx (+ cy (* 7.0 s))) (list cx (+ cy (* 2.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 3.0 s)) (+ cy (* 2.0 s))) (list (+ cx (* 3.0 s)) (+ cy (* 2.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 3.0 s)) (- cy (* 2.0 s))) (list (+ cx (* 3.0 s)) (- cy (* 2.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list cx (- cy (* 2.0 s))) (list cx (- cy (* 7.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 2.5 s)) (+ cy (* 1.5 s))) (list (+ cx (* 2.5 s)) (- cy (* 1.5 s))) \"\")");
                sb.AppendLine("  (if (and lbl (/= lbl \"\")) (progn (ai:layer \"E-TEXT\" 7) (command \"_TEXT\" (list (+ cx (* 4.5 s)) cy) (* 2.2 s) 0 lbl)))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:iec-coil (pt scl lbl / cx cy s)");
                sb.AppendLine("  (setq s (if scl scl 1.0) cx (car pt) cy (cadr pt))");
                sb.AppendLine("  (ai:layer \"E-SYM-IEC\" 4)");
                sb.AppendLine("  (command \"_LINE\" (list cx (+ cy (* 5.0 s))) (list cx (+ cy (* 3.0 s))) \"\")");
                sb.AppendLine("  (command \"_RECTANG\" (list (- cx (* 4.0 s)) (- cy (* 3.0 s))) (list (+ cx (* 4.0 s)) (+ cy (* 3.0 s))))");
                sb.AppendLine("  (command \"_LINE\" (list cx (- cy (* 3.0 s))) (list cx (- cy (* 5.0 s))) \"\")");
                sb.AppendLine("  (if (and lbl (/= lbl \"\")) (progn (ai:layer \"E-TEXT\" 7) (command \"_TEXT\" \"_J\" \"_MC\" pt (* 2.0 s) 0 lbl)))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:iec-overload (pt scl lbl / cx cy s)");
                sb.AppendLine("  (setq s (if scl scl 1.0) cx (car pt) cy (cadr pt))");
                sb.AppendLine("  (ai:layer \"E-SYM-IEC\" 4)");
                sb.AppendLine("  (command \"_RECTANG\" (list (- cx (* 3.0 s)) (- cy (* 5.0 s))) (list (+ cx (* 3.0 s)) (+ cy (* 5.0 s))))");
                sb.AppendLine("  (command \"_PLINE\" (list (- cx (* 2.0 s)) (+ cy (* 3.0 s))) (list (+ cx (* 2.0 s)) (+ cy s)) (list (- cx (* 2.0 s)) (- cy s)) (list (+ cx (* 2.0 s)) (- cy (* 3.0 s))) \"\")");
                sb.AppendLine("  (if (and lbl (/= lbl \"\")) (progn (ai:layer \"E-TEXT\" 7) (command \"_TEXT\" (list (+ cx (* 4.5 s)) cy) (* 2.2 s) 0 lbl)))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:iec-motor (pt scl lbl rating / cx cy s)");
                sb.AppendLine("  (setq s (if scl scl 1.0) cx (car pt) cy (cadr pt))");
                sb.AppendLine("  (ai:layer \"E-SYM-IEC\" 4)");
                sb.AppendLine("  (command \"_CIRCLE\" pt (* 12.0 s))");
                sb.AppendLine("  (ai:layer \"E-TEXT\" 7)");
                sb.AppendLine("  (command \"_TEXT\" \"_J\" \"_MC\" (list cx (+ cy (* 2.0 s))) (* 4.5 s) 0 \"M 3~\")");
                sb.AppendLine("  (if (and lbl (/= lbl \"\")) (command \"_TEXT\" \"_J\" \"_MC\" (list cx (- cy (* 4.0 s))) (* 2.4 s) 0 lbl))");
                sb.AppendLine("  (if (and rating (/= rating \"\")) (command \"_TEXT\" \"_J\" \"_MC\" (list cx (- cy (* 16.0 s))) (* 2.0 s) 0 rating))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:iec-pushbtn (pt scl isnc lbl / cx cy s)");
                sb.AppendLine("  (setq s (if scl scl 1.0) cx (car pt) cy (cadr pt))");
                sb.AppendLine("  (ai:layer \"E-SYM-IEC\" 4)");
                sb.AppendLine("  (command \"_LINE\" (list cx (+ cy (* 7.0 s))) (list cx (+ cy (* 2.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 3.0 s)) (+ cy (* 2.0 s))) (list (+ cx (* 3.0 s)) (+ cy (* 2.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 3.0 s)) (- cy (* 2.0 s))) (list (+ cx (* 3.0 s)) (- cy (* 2.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list cx (- cy (* 2.0 s))) (list cx (- cy (* 5.0 s))) \"\")");
                sb.AppendLine("  (command \"_CIRCLE\" (list cx (+ cy (* 8.5 s))) (* 1.6 s))");
                sb.AppendLine("  (if (= isnc 1) (command \"_LINE\" (list (- cx (* 2.5 s)) (+ cy (* 1.5 s))) (list (+ cx (* 2.5 s)) (- cy (* 1.5 s))) \"\"))");
                sb.AppendLine("  (if (and lbl (/= lbl \"\")) (progn (ai:layer \"E-TEXT\" 7) (command \"_TEXT\" (list (+ cx (* 4.5 s)) cy) (* 2.0 s) 0 lbl)))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:iec-lamp (pt scl lbl / cx cy s)");
                sb.AppendLine("  (setq s (if scl scl 1.0) cx (car pt) cy (cadr pt))");
                sb.AppendLine("  (ai:layer \"E-SYM-IEC\" 4)");
                sb.AppendLine("  (command \"_LINE\" (list cx (+ cy (* 5.0 s))) (list cx (+ cy (* 3.0 s))) \"\")");
                sb.AppendLine("  (command \"_CIRCLE\" pt (* 3.0 s))");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 2.1 s)) (+ cy (* 2.1 s))) (list (+ cx (* 2.1 s)) (- cy (* 2.1 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 2.1 s)) (- cy (* 2.1 s))) (list (+ cx (* 2.1 s)) (+ cy (* 2.1 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list cx (- cy (* 3.0 s))) (list cx (- cy (* 5.0 s))) \"\")");
                sb.AppendLine("  (if (and lbl (/= lbl \"\")) (progn (ai:layer \"E-TEXT\" 7) (command \"_TEXT\" (list (+ cx (* 4.5 s)) cy) (* 2.0 s) 0 lbl)))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:iec-pe (pt scl / cx cy s)");
                sb.AppendLine("  (setq s (if scl scl 1.0) cx (car pt) cy (cadr pt))");
                sb.AppendLine("  (ai:layer \"E-SYM-IEC\" 3)");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 5.0 s)) cy) (list (+ cx (* 5.0 s)) cy) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 3.5 s)) (- cy (* 2.0 s))) (list (+ cx (* 3.5 s)) (- cy (* 2.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 2.0 s)) (- cy (* 4.0 s))) (list (+ cx (* 2.0 s)) (- cy (* 4.0 s))) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* 0.8 s)) (- cy (* 6.0 s))) (list (+ cx (* 0.8 s)) (- cy (* 6.0 s))) \"\")");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:ladder (pt w rungs sp l1 l2 / x0 y0 i ry htot)");
                sb.AppendLine("  (setq x0 (car pt) y0 (cadr pt) htot (* rungs sp) i 0)");
                sb.AppendLine("  (ai:layer \"WIRES\" 2)");
                sb.AppendLine("  (command \"_LINE\" (list x0 y0) (list x0 (- y0 htot)) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (+ x0 w) y0) (list (+ x0 w) (- y0 htot)) \"\")");
                sb.AppendLine("  (ai:layer \"E-TEXT\" 7)");
                sb.AppendLine("  (command \"_TEXT\" \"_J\" \"_MC\" (list x0 (+ y0 (* 0.15 sp))) (* 0.2 sp) 0 (if l1 l1 \"L1\"))");
                sb.AppendLine("  (command \"_TEXT\" \"_J\" \"_MC\" (list (+ x0 w) (+ y0 (* 0.15 sp))) (* 0.2 sp) 0 (if l2 l2 \"L2\"))");
                sb.AppendLine("  (repeat rungs");
                sb.AppendLine("    (setq ry (- y0 (* (+ i 0.5) sp)))");
                sb.AppendLine("    (ai:layer \"WIRES\" 2)");
                sb.AppendLine("    (command \"_LINE\" (list x0 ry) (list (+ x0 w) ry) \"\")");
                sb.AppendLine("    (ai:layer \"E-TEXT\" 7)");
                sb.AppendLine("    (command \"_TEXT\" \"_J\" \"_MR\" (list (- x0 (* 0.2 sp)) ry) (* 0.18 sp) 0 (itoa (+ i 1)))");
                sb.AppendLine("    (setq i (+ i 1))");
                sb.AppendLine("  )");
                sb.AppendLine(")");
                sb.AppendLine(";; === CIVIL 3D / SURVEY / ALIGNMENT / PROFILE / BATCH DOCUMENTATION LIBRARY ===");
                sb.AppendLine("(defun ai:spot-elev (pt z desc / cx cy s)");
                sb.AppendLine("  (setq cx (car pt) cy (cadr pt) s 0.4)");
                sb.AppendLine("  (ai:layer \"C-TOPO-SPOT\" 3)");
                sb.AppendLine("  (command \"_POINT\" (list cx cy z))");
                sb.AppendLine("  (command \"_LINE\" (list (- cx s) cy) (list (+ cx s) cy) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list cx (- cy s)) (list cx (+ cy s)) \"\")");
                sb.AppendLine("  (command \"_TEXT\" (list (+ cx 0.6) (+ cy 0.2)) 0.35 0 (strcat (if (>= z 0) \"+\" \"\") (rtos z 2 2) (if (and desc (/= desc \"\")) (strcat \" \" desc) \"\")))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:parcel-tag (pt name area_m2)");
                sb.AppendLine("  (ai:layer \"C-PROP-ANNO\" 7)");
                sb.AppendLine("  (command \"_TEXT\" \"_J\" \"_MC\" pt 0.40 0 name)");
                sb.AppendLine("  (if area_m2 (command \"_TEXT\" \"_J\" \"_MC\" (list (car pt) (- (cadr pt) 0.6)) 0.30 0 (strcat (rtos area_m2 2 1) \" m2\")))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:pipe-mh (pt name rim_z inv_z / depth)");
                sb.AppendLine("  (ai:layer \"C-STRM-STRC\" 3)");
                sb.AppendLine("  (command \"_CIRCLE\" pt 0.60)");
                sb.AppendLine("  (command \"_CIRCLE\" pt 0.45)");
                sb.AppendLine("  (setq depth (- rim_z inv_z))");
                sb.AppendLine("  (ai:layer \"C-STRM-TEXT\" 7)");
                sb.AppendLine("  (command \"_TEXT\" (list (+ (car pt) 0.8) (+ (cadr pt) 0.5)) 0.30 0 (strcat name \" | GL:\" (rtos rim_z 2 2)))");
                sb.AppendLine("  (command \"_TEXT\" (list (+ (car pt) 0.8) (- (cadr pt) 0.1)) 0.28 0 (strcat \"IL:\" (rtos inv_z 2 2) \" | D:\" (rtos depth 2 2) \"m\"))");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:alignment (pts step / i p p1 p2 dx dy len dist_acc nx ny cur_d ratio sx sy sta_lbl tick_h rem_d)");
                sb.AppendLine("  (if (>= (length pts) 2)");
                sb.AppendLine("    (progn");
                sb.AppendLine("      (ai:layer \"C-ROAD-CNTR\" 1)");
                sb.AppendLine("      (command \"_PLINE\")");
                sb.AppendLine("      (foreach p pts (command p))");
                sb.AppendLine("      (command \"\")");
                sb.AppendLine("      (setq i 0 dist_acc 0.0 tick_h (* step 0.08) cur_d 0.0)");
                sb.AppendLine("      (while (< i (- (length pts) 1))");
                sb.AppendLine("        (setq p1 (nth i pts) p2 (nth (+ i 1) pts))");
                sb.AppendLine("        (setq dx (- (car p2) (car p1)) dy (- (cadr p2) (cadr p1)))");
                sb.AppendLine("        (setq len (sqrt (+ (* dx dx) (* dy dy))))");
                sb.AppendLine("        (if (> len 0.001)");
                sb.AppendLine("          (progn");
                sb.AppendLine("            (setq nx (/ (- dy) len) ny (/ dx len))");
                sb.AppendLine("            (while (<= cur_d (+ dist_acc len 0.001))");
                sb.AppendLine("              (setq ratio (/ (- cur_d dist_acc) len))");
                sb.AppendLine("              (setq sx (+ (car p1) (* ratio dx)) sy (+ (cadr p1) (* ratio dy)))");
                sb.AppendLine("              (ai:layer \"C-ROAD-STAT\" 2)");
                sb.AppendLine("              (command \"_LINE\" (list (- sx (* nx tick_h)) (- sy (* ny tick_h))) (list (+ sx (* nx tick_h)) (+ sy (* ny tick_h))) \"\")");
                sb.AppendLine("              (setq rem_d (rem cur_d 1000.0))");
                sb.AppendLine("              (setq sta_lbl (strcat (itoa (fix (/ cur_d 1000.0))) \"+\" (if (< rem_d 100.0) \"0\" \"\") (if (< rem_d 10.0) \"0\" \"\") (itoa (fix rem_d))))");
                sb.AppendLine("              (command \"_TEXT\" (list (+ sx (* nx (* tick_h 1.4))) (+ sy (* ny (* tick_h 1.4)))) (* tick_h 0.9) 0 sta_lbl)");
                sb.AppendLine("              (setq cur_d (+ cur_d step))");
                sb.AppendLine("            )");
                sb.AppendLine("          )");
                sb.AppendLine("        )");
                sb.AppendLine("        (setq dist_acc (+ dist_acc len) i (+ i 1))");
                sb.AppendLine("      )");
                sb.AppendLine("    )");
                sb.AppendLine("  )");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:profile (pt w h min_z z_step sta_step / x0 y0 z_cur y_cur x_cur)");
                sb.AppendLine("  (setq x0 (car pt) y0 (cadr pt))");
                sb.AppendLine("  (ai:layer \"C-PROF-GRID\" 8)");
                sb.AppendLine("  (command \"_RECTANG\" pt (list (+ x0 w) (+ y0 h)))");
                sb.AppendLine("  (setq z_cur 0.0)");
                sb.AppendLine("  (while (<= z_cur (+ h 0.001))");
                sb.AppendLine("    (setq y_cur (+ y0 z_cur))");
                sb.AppendLine("    (ai:layer \"C-PROF-GRID\" 8)");
                sb.AppendLine("    (command \"_LINE\" (list x0 y_cur) (list (+ x0 w) y_cur) \"\")");
                sb.AppendLine("    (ai:layer \"C-PROF-TEXT\" 7)");
                sb.AppendLine("    (command \"_TEXT\" \"_J\" \"_MR\" (list (- x0 1.0) y_cur) (* z_step 0.28) 0 (rtos (+ min_z z_cur) 2 1))");
                sb.AppendLine("    (setq z_cur (+ z_cur z_step))");
                sb.AppendLine("  )");
                sb.AppendLine("  (setq x_cur 0.0)");
                sb.AppendLine("  (while (<= x_cur (+ w 0.001))");
                sb.AppendLine("    (ai:layer \"C-PROF-GRID\" 8)");
                sb.AppendLine("    (command \"_LINE\" (list (+ x0 x_cur) y0) (list (+ x0 x_cur) (+ y0 h)) \"\")");
                sb.AppendLine("    (ai:layer \"C-PROF-TEXT\" 7)");
                sb.AppendLine("    (command \"_TEXT\" \"_J\" \"_TC\" (list (+ x0 x_cur) (- y0 1.0)) (* z_step 0.25) 0 (strcat \"0+\" (itoa (fix x_cur))))");
                sb.AppendLine("    (setq x_cur (+ x_cur sta_step))");
                sb.AppendLine("  )");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:replace-text (old_s new_s / ss i ent edata txt)");
                sb.AppendLine("  (if (setq ss (ssget \"_X\" '((0 . \"TEXT,MTEXT\"))))");
                sb.AppendLine("    (progn");
                sb.AppendLine("      (setq i 0)");
                sb.AppendLine("      (repeat (sslength ss)");
                sb.AppendLine("        (setq ent (ssname ss i) edata (entget ent) txt (cdr (assoc 1 edata)))");
                sb.AppendLine("        (if (and txt (vl-string-search old_s txt))");
                sb.AppendLine("          (progn");
                sb.AppendLine("            (setq txt (vl-string-subst new_s old_s txt))");
                sb.AppendLine("            (entmod (subst (cons 1 txt) (assoc 1 edata) edata))");
                sb.AppendLine("          )");
                sb.AppendLine("        )");
                sb.AppendLine("        (setq i (+ i 1))");
                sb.AppendLine("      )");
                sb.AppendLine("    )");
                sb.AppendLine("  )");
                sb.AppendLine(")");
                sb.AppendLine(";; === HVAC / FIRE / STAIRCASE ARCHITECTURAL HELPERS ===");
                sb.AppendLine("(defun ai:stair (pt w risers tread_d / x0 y0 i sx len midy)");
                sb.AppendLine("  (if (and (> risers 0) (> tread_d 0.0) (> w 0.0))");
                sb.AppendLine("    (progn");
                sb.AppendLine("      (setq x0 (car pt) y0 (cadr pt) len (* risers tread_d) midy (+ y0 (/ w 2.0)) i 0)");
                sb.AppendLine("      (ai:layer \"A-STRS\" 3)");
                sb.AppendLine("      (command \"_RECTANG\" pt (list (+ x0 len) (+ y0 w)))");
                sb.AppendLine("      (while (< i risers)");
                sb.AppendLine("        (setq sx (+ x0 (* i tread_d)))");
                sb.AppendLine("        (if (> i 0) (command \"_LINE\" (list sx y0) (list sx (+ y0 w)) \"\"))");
                sb.AppendLine("        (setq i (+ i 1))");
                sb.AppendLine("      )");
                sb.AppendLine("      (ai:layer \"A-ANNO-TEXT\" 2)");
                sb.AppendLine("      (command \"_LINE\" (list (+ x0 (* 0.5 tread_d)) midy) (list (- (+ x0 len) (* 0.3 tread_d)) midy) \"\")");
                sb.AppendLine("      (command \"_LINE\" (list (- (+ x0 len) (* 0.7 tread_d)) (+ midy (* 0.15 w))) (list (- (+ x0 len) (* 0.3 tread_d)) midy) (list (- (+ x0 len) (* 0.7 tread_d)) (- midy (* 0.15 w))) \"\")");
                sb.AppendLine("      (command \"_TEXT\" \"_J\" \"_BC\" (list (+ x0 (/ len 2.0)) (+ midy (* 0.12 w))) 0.18 0 (strcat \"UP \" (itoa risers) \"R\"))");
                sb.AppendLine("    )");
                sb.AppendLine("  )");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:diffuser (pt sz / cx cy h nh)");
                sb.AppendLine("  (setq cx (car pt) cy (cadr pt) h (/ (if sz sz 0.6) 2.0) nh (* h 0.55))");
                sb.AppendLine("  (ai:layer \"M-DUCT-SUPP\" 4)");
                sb.AppendLine("  (command \"_RECTANG\" (list (- cx h) (- cy h)) (list (+ cx h) (+ cy h)))");
                sb.AppendLine("  (command \"_RECTANG\" (list (- cx nh) (- cy nh)) (list (+ cx nh) (+ cy nh)))");
                sb.AppendLine("  (command \"_LINE\" (list (- cx h) (- cy h)) (list (+ cx h) (+ cy h)) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list (- cx h) (+ cy h)) (list (+ cx h) (- cy h)) \"\")");
                sb.AppendLine(")");
                sb.AppendLine("(defun ai:sprinkler (pt / cx cy r)");
                sb.AppendLine("  (setq cx (car pt) cy (cadr pt) r 0.14)");
                sb.AppendLine("  (ai:layer \"M-FIRE-SPRN\" 1)");
                sb.AppendLine("  (command \"_CIRCLE\" pt r)");
                sb.AppendLine("  (command \"_CIRCLE\" pt (* r 0.45))");
                sb.AppendLine("  (command \"_LINE\" (list (- cx (* r 1.2)) cy) (list (+ cx (* r 1.2)) cy) \"\")");
                sb.AppendLine("  (command \"_LINE\" (list cx (- cy (* r 1.2))) (list cx (+ cy (* r 1.2))) \"\")");
                sb.AppendLine(")");
                sb.AppendLine(";; ================================================");

                // 3. Custom error trap (closes UNDO group cleanly if aborted)
                sb.AppendLine("(defun *error* (msg)");
                sb.AppendLine("  (setvar \"REGENMODE\" 1)");
                sb.AppendLine("  (setvar \"HIGHLIGHT\" 1)");
                sb.AppendLine("  (if (and cad_ai_undo_active (= (logand (getvar \"UNDOCTL\") 8) 8)) (command \"_UNDO\" \"_E\"))");
                sb.AppendLine("  (setvar \"CMDECHO\" 1)");
                sb.AppendLine("  (cad:write-status (strcat \"ERR|\" (if msg msg \"AutoCAD LISP Runtime Error\")))");
                sb.AppendLine("  (princ (strcat \"\\n[CAD AI Trapped] \" (if msg msg \"\")))");
                sb.AppendLine("  (princ)");
                sb.AppendLine(")");

                // 4. Write already-validated sanitized LISP code
                sb.AppendLine(sanitizedCode);

                // 5. Auto-invoke any defined command (e.g. defun c:Something) safely wrapped in vl-catch-all-apply
                var matches = Regex.Matches(sanitizedCode, @"\(defun\s+c:([a-zA-Z0-9_\-]+)", RegexOptions.IgnoreCase);
                foreach (Match m in matches)
                {
                    if (m.Success)
                    {
                        string cmd = m.Groups[1].Value;
                        sb.AppendLine(string.Format("(setq cad_ai_res (vl-catch-all-apply '(lambda () (c:{0}))))", cmd));
                        sb.AppendLine("(if (vl-catch-all-error-p cad_ai_res) (progn (setq cad_ai_err (vl-catch-all-error-message cad_ai_res)) (princ (strcat \"\\n[CAD AI Warning] Executed with notice: \" cad_ai_err))))");
                    }
                }

                // 6. AgentCAD Post-Build Validation, Single Regen, Conditional Zoom & Close UNDO Group
                sb.AppendLine("(setq cad_ai_after (if (ssget \"_X\") (sslength (ssget \"_X\")) 0))");
                sb.AppendLine("(setq cad_ai_delta (- cad_ai_after cad_ai_before))");
                sb.AppendLine("(setvar \"REGENMODE\" 1)");
                sb.AppendLine("(setvar \"HIGHLIGHT\" 1)");
                sb.AppendLine("(command \"_REGEN\")");
                if (zoomToExtents)
                {
                    sb.AppendLine("(command \"_ZOOM\" \"_E\")");
                }
                sb.AppendLine("(if (and cad_ai_undo_active (= (logand (getvar \"UNDOCTL\") 8) 8)) (command \"_UNDO\" \"_E\"))");
                sb.AppendLine("(setvar \"CMDECHO\" 1)");
                sb.AppendLine("(if (/= cad_ai_err \"\") (cad:write-status (strcat \"ERR|\" cad_ai_err)) (cad:write-status (strcat \"OK|\" (itoa cad_ai_delta))))");
                sb.AppendLine("(princ (strcat \"\\n[CAD AI Audit] Build validated: \" (itoa cad_ai_delta) \" new entities created (1-Click Undo Ready).\\n\"))");
                sb.AppendLine("(princ)");

                // UTF-8 without BOM preserves Arabic/Unicode strings cleanly in AutoCAD 2022 without breaking (load ...)
                File.WriteAllText(lspPath, sb.ToString(), new UTF8Encoding(false));

                string normalizedPath = lspPath.Replace("\\", "/");
                string executeCommand = string.Format("(load \"{0}\")\n", normalizedPath);

                doc.SendStringToExecute(executeCommand, true, false, false);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "AutoCAD Execution Error: " + ex.Message;
                return false;
            }
        }

        public static bool UndoLastAiAction(out string errorMessage)
        {
            errorMessage = string.Empty;
            var doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active AutoCAD drawing found.";
                return false;
            }
            try
            {
                doc.SendStringToExecute("_U\n", true, false, false);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Precision sanitizer that removes ONLY actual interactive command calls to boundary/hatch.
        /// Converts Common Lisp `let` into standard AutoLISP `setq`.
        /// </summary>
        public static string SanitizeLisp(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return string.Empty;

            // 1. Remove only actual command calls to boundary, bpoly, hatch, bhatch
            string sanitized = Regex.Replace(
                code,
                @"\((?:command|vl-cmdf)\s+[""'][-_.]*(?:boundary|bpoly|hatch|bhatch)[""'][^\r\n\)]*\)",
                "(princ)",
                RegexOptions.IgnoreCase
            );

            // 2. Safety net for Common Lisp `let` -> convert to (progn (setq ...))
            sanitized = Regex.Replace(sanitized, @"\(let\s*\(\s*\(([a-zA-Z0-9_\-]+)\s+([^\)]+)\)\s*\)", "(progn (setq $1 $2) ", RegexOptions.IgnoreCase);
            sanitized = Regex.Replace(sanitized, @"\(let\s*\(\s*\(([a-zA-Z0-9_\-]+)\s+([^\)]+)\)\s*\(([a-zA-Z0-9_\-]+)\s+([^\)]+)\)\s*\)", "(progn (setq $1 $2 $3 $4) ", RegexOptions.IgnoreCase);
            sanitized = Regex.Replace(sanitized, @"\(let\s*\(\s*\(([a-zA-Z0-9_\-]+)\s+([^\)]+)\)\s*\(([a-zA-Z0-9_\-]+)\s+([^\)]+)\)\s*\(([a-zA-Z0-9_\-]+)\s+([^\)]+)\)\s*\(([a-zA-Z0-9_\-]+)\s+([^\)]+)\)\s*\)", "(progn (setq $1 $2 $3 $4 $5 $6 $7 $8) ", RegexOptions.IgnoreCase);

            return sanitized;
        }

        /// <summary>
        /// Validates AutoLISP syntax (balanced parentheses and string quotes, ignoring comments)
        /// before sending the script to AutoCAD, enabling instant Self-Healing retries on AI syntax errors.
        /// </summary>
        public static bool ValidateLisp(string code, out string errorReason)
        {
            errorReason = string.Empty;
            if (string.IsNullOrWhiteSpace(code))
            {
                errorReason = "Empty AutoLISP script.";
                return false;
            }

            int depth = 0;
            int line = 1;
            bool inString = false;
            bool inComment = false;
            bool hasOpenParen = false;

            for (int i = 0; i < code.Length; i++)
            {
                char ch = code[i];
                if (ch == '\n')
                {
                    line++;
                    inComment = false;
                    continue;
                }

                if (inComment) continue;

                if (inString)
                {
                    if (ch == '\\' && i + 1 < code.Length)
                    {
                        i++; // skip escaped char inside AutoLISP string
                        continue;
                    }
                    if (ch == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (ch == ';')
                {
                    inComment = true;
                    continue;
                }

                if (ch == '"')
                {
                    inString = true;
                    continue;
                }

                if (ch == '(')
                {
                    depth++;
                    hasOpenParen = true;
                }
                else if (ch == ')')
                {
                    depth--;
                    if (depth < 0)
                    {
                        errorReason = string.Format("Unexpected extra closing parenthesis ')' at line {0}.", line);
                        return false;
                    }
                }
            }

            if (inString)
            {
                errorReason = "Unclosed string literal '\"' in AutoLISP script.";
                return false;
            }

            if (depth > 0)
            {
                errorReason = string.Format("Missing {0} closing parenthesis ')' before end of script.", depth);
                return false;
            }

            if (!hasOpenParen)
            {
                errorReason = "No valid AutoLISP expressions '(...)' found.";
                return false;
            }

            return true;
        }
    }
}
