import os
import tempfile
import logging
from fastapi import FastAPI, UploadFile, File, HTTPException
from fastapi.responses import JSONResponse

# Setup logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger("docling-service")

app = FastAPI(title="MARVIS Docling Service", version="1.0.0")

# Attempt to load docling converter
HAS_DOCLING = False
try:
    from docling.document_converter import DocumentConverter
    logger.info("Docling library imported successfully.")
    HAS_DOCLING = True
except ImportError:
    logger.warning("Docling library not found. Falling back to standard parsers.")

@app.get("/health")
def health():
    return {"status": "ok", "has_docling": HAS_DOCLING}

@app.post("/extract")
async def extract_document(file: UploadFile = File(...)):
    filename = file.filename
    logger.info(f"Received file for extraction: {filename}")
    
    # Save file to a temporary location
    suffix = os.path.splitext(filename)[1].lower()
    with tempfile.NamedTemporaryFile(delete=False, suffix=suffix) as tmp:
        content = await file.read()
        tmp.write(content)
        tmp_path = tmp.name
        
    try:
        text_content = ""
        chunks = []
        
        # Method 1: Try to parse using Docling
        if HAS_DOCLING:
            try:
                converter = DocumentConverter()
                result = converter.convert(tmp_path)
                # Export to markdown as standard docling format
                text_content = result.document.export_to_markdown()
                logger.info("Extraction using Docling successful.")
            except Exception as ex:
                logger.error(f"Docling conversion failed: {str(ex)}. Trying fallback.")
                text_content = ""
                
        # Method 2: Fallback extraction
        if not text_content:
            text_content = fallback_extract(tmp_path, suffix)
            logger.info("Extraction using fallback parser successful.")

        # Perform simple chunking if text was found
        if text_content:
            chunks = simple_chunk(text_content)
        
        return {
            "filename": filename,
            "text": text_content,
            "chunks": chunks,
            "parser_used": "docling" if HAS_DOCLING and text_content else "fallback"
        }
        
    except Exception as e:
        logger.error(f"Extraction failed: {str(e)}")
        raise HTTPException(status_code=500, detail=f"Extraction failed: {str(e)}")
    finally:
        if os.path.exists(tmp_path):
            os.remove(tmp_path)

def fallback_extract(file_path: str, suffix: str) -> str:
    # Basic fallbacks for txt, pdf, docx, csv, xlsx, pptx
    if suffix == ".txt":
        with open(file_path, "r", encoding="utf-8", errors="ignore") as f:
            return f.read()
            
    elif suffix == ".pdf":
        try:
            import pypdf
            reader = pypdf.PdfReader(file_path)
            return "\n\n".join([page.extract_text() for page in reader.pages if page.extract_text()])
        except Exception as e:
            logger.error(f"pypdf fallback failed: {str(e)}")
            
    elif suffix == ".docx":
        try:
            import docx
            doc = docx.Document(file_path)
            return "\n".join([p.text for p in doc.paragraphs])
        except Exception as e:
            logger.error(f"docx fallback failed: {str(e)}")
            
    elif suffix in (".xlsx", ".csv"):
        try:
            if suffix == ".csv":
                with open(file_path, "r", encoding="utf-8", errors="ignore") as f:
                    return f.read()
            else:
                import openpyxl
                wb = openpyxl.load_workbook(file_path, read_only=True)
                lines = []
                for sheet in wb.worksheets:
                    lines.append(f"Sheet: {sheet.title}")
                    for row in sheet.iter_rows(values_only=True):
                        lines.append(", ".join([str(val) if val is not None else "" for val in row]))
                return "\n".join(lines)
        except Exception as e:
            logger.error(f"spreadsheet fallback failed: {str(e)}")
            
    elif suffix == ".pptx":
        try:
            import pptx
            prs = pptx.Presentation(file_path)
            text_runs = []
            for slide in prs.slides:
                for shape in slide.shapes:
                    if hasattr(shape, "text"):
                        text_runs.append(shape.text)
            return "\n\n".join(text_runs)
        except Exception as e:
            logger.error(f"pptx fallback failed: {str(e)}")
            
    return "Unsupported format or parsing failed."

def simple_chunk(text: str, chunk_size: int = 1000, overlap: int = 150) -> list:
    # Character-based simple chunking to match token estimation roughly
    # 1 token is ~4 characters in English
    char_chunk_size = chunk_size * 4
    char_overlap = overlap * 4
    
    chunks = []
    start = 0
    while start < len(text):
        end = start + char_chunk_size
        chunk_text = text[start:end]
        chunks.append(chunk_text)
        start += (char_chunk_size - char_overlap)
        if start >= len(text) or char_chunk_size <= char_overlap:
            break
    return chunks
