# 📚 Personal Data Assistant v2

> An intelligent AI-powered chatbot application that lets you upload PDF documents and engage in natural conversations about their content. Built with Flask, LangChain, and Hugging Face models.

## ✨ Features

- **📄 PDF Document Processing**: Upload and parse PDF files for intelligent content analysis
- **🤖 AI-Powered Conversations**: Interact with advanced language models (DeepSeek-V3.2) trained on your documents
- **🔍 Semantic Search**: Retrieve relevant content chunks from documents using embeddings
- **💾 Vector Database**: Leverage Chroma vector store for efficient document retrieval
- **🌙 Dark/Light Mode**: Toggle between light and dark themes for comfortable viewing
- **⚡ Real-time Chat Interface**: Responsive web interface with loading animations
- **🔄 Conversation History**: Maintains chat history for context-aware responses

## 🏗️ Project Architecture
![Personal Data Assistant Design](Design-v2.png)

### Tech Stack

| Component | Technology | Purpose |
|-----------|-----------|---------|
| **Backend** | Flask | RESTful API server |
| **Frontend** | HTML5, CSS3, JavaScript | Interactive web interface |
| **LLM Framework** | LangChain | Orchestration of AI workflows |
| **Language Model** | DeepSeek-V3.2 | Natural language understanding & generation |
| **Embeddings** | Sentence-Transformers (MiniLM-L6-v2) | Document vectorization |
| **Vector Store** | Chroma | Semantic document retrieval |
| **PDF Processing** | PyPDF | PDF parsing and text extraction |
| **GPU Support** | PyTorch | Hardware acceleration (CUDA/MPS) |

### Directory Structure

```
Personal Data Assistant v2/
├── server.py                 # Flask application entry point
├── worker_huggingFace.py     # AI/LLM worker module
├── requirements.txt          # Python dependencies
├── Dockerfile               # Container configuration
├── README.MD                # This file
│
├── templates/
│   └── index.html          # Main chat interface
│
└── static/
    ├── script.js           # Frontend logic & API calls
    └── style.css           # Styling & theme management
```

## 🚀 Getting Started

### Prerequisites

- Python 3.10+
- Virtual environment (recommended)
- Hugging Face API token (free from [huggingface.co](https://huggingface.co))
- 2GB+ RAM for running language models

### Installation

#### Option 1: Local Development

1. **Clone or navigate to the project directory**
   ```bash
   cd "Personal Data Assistant v2"
   ```

2. **Create and activate virtual environment**
   ```bash
   python3 -m venv .venv
   source .venv/bin/activate  # On Windows: .venv\Scripts\activate
   ```

3. **Install dependencies**
   ```bash
   pip install -r requirements.txt
   ```

4. **Run the application**
   ```bash
   python server.py
   ```

5. **Access the application**
   - Open your browser and navigate to: **http://127.0.0.1:8000**

#### Option 2: Docker Deployment

1. **Build the Docker image**
   ```bash
   docker build --no-cache -t personal-data-assistant .
   ```

2. **Run the container**
   ```bash
   docker run -p 8000:8000 personal-data-assistant
   ```

3. **Access the application**
   - Open your browser and navigate to: **http://localhost:8000**

## 📖 Usage Guide

### 1. Upload a PDF Document
- Click the file upload area or drag-and-drop a PDF file
- Wait for the document to be processed and embedded
- The system will extract text and create vector embeddings

### 2. Ask Questions
- Type your question about the document content
- The AI will retrieve relevant sections and generate an answer
- Questions are processed in the context of the entire conversation

### 3. View Chat History
- Your conversation history is maintained during the session
- Each message pair is displayed with timestamps
- Previous context helps the AI provide more relevant answers

## 🔧 Configuration

### Environment Variables (.env)

This project now reads secrets from a `.env` file via `python-dotenv`.

1. Create a `.env` file in the project root:
   ```bash
   touch .env
   ```

2. Add your Hugging Face API token:
   ```ini
   HUGGINGFACEHUB_API_TOKEN=hf_your_real_token_here
   ```

3. Restart the app if already running.

The token is loaded in `worker_huggingFace.py`:

```python
from dotenv import load_dotenv
load_dotenv()

hf_token = os.getenv("HUGGINGFACEHUB_API_TOKEN")
if not hf_token:
    raise RuntimeError("Missing HUGGINGFACEHUB_API_TOKEN in environment.")
```

### Other configuration settings

```python
repo_id="deepseek-ai/DeepSeek-V3.2"  # LLM model
temperature=0.1                       # Response randomness (0-1)
max_new_tokens=600                    # Max response length
model_name="sentence-transformers/all-MiniLM-L6-v2"
search_kwargs={"k": 3}
chunk_size=1024
chunk_overlap=64
```

### Language Models Available

You can switch between different LLMs by changing the `repo_id`:

- **Meta-Llama-3.1-8B-Instruct** - Fast, multilingual
- **DeepSeek-V3.2** - Highly capable (current default)
- **Mistral-7B-Instruct** - Fast and efficient
- Any other Hugging Face hosted model

## 📊 How It Works

### Document Processing Pipeline

```
PDF Upload
    ↓
PDF Text Extraction (PyPDF)
    ↓
Text Splitting (1024 tokens, 64 overlap)
    ↓
Embedding Generation (MiniLM-L6-v2)
    ↓
Vector Storage (Chroma Database)
```

### Query Processing Pipeline

```
User Question
    ↓
Vector Search (Retrieve 3 most relevant chunks)
    ↓
Context Building (Combine chunks with conversation history)
    ↓
LLM Generation (DeepSeek-V3.2)
    ↓
Response Display
```

## 🛠️ API Endpoints

### `GET /`
Returns the main chat interface (HTML page)

### `POST /process-message`
**Request:**
```json
{
  "userMessage": "What does the document say about X?"
}
```

**Response:**
```json
{
  "botResponse": "Based on the document, ..."
}
```

### `POST /process-document`
**Request:** Multipart form data with PDF file upload

**Response:**
```json
{
  "botResponse": "Document processed successfully. You can now ask me questions about it."
}
```

## 🎨 Frontend Features

- **Responsive Design**: Optimized for desktop and tablet views
- **Bootstrap Integration**: Clean, modern UI components
- **Font Awesome Icons**: Professional icon set
- **Smooth Animations**: Loading indicators and transitions
- **Light/Dark Mode**: Theme switcher for user preference
- **Real-time Updates**: Live chat message streaming



## 🔐 Security Considerations

- API tokens are stored in environment variables
- CORS is enabled for cross-origin requests
- File uploads are saved locally (consider adding virus scanning)
- Input validation is recommended for production

## 📝 Dependencies

### Core Dependencies
- **Flask** (3.1.0) - Web framework
- **LangChain** (0.1.14) - LLM orchestration
- **Chroma** (0.4.24) - Vector database
- **PyTorch** (2.0.1) - ML framework
- **Transformers** - NLP models

### Full List
See `requirements.txt` for complete dependency list with pinned versions

## 🐛 Troubleshooting

### Issue: Import errors with langchain
**Solution**: Ensure version compatibility by running:
```bash
pip install -r requirements.txt --force-reinstall
```

### Issue: GPU not detected (CUDA/MPS)
**Solution**: The app will fallback to CPU. For GPU support:
- Install CUDA toolkit (NVIDIA)
- Update PyTorch with CUDA support: `pip install torch --index-url https://download.pytorch.org/whl/cu118`

### Issue: Slow PDF processing
**Solution**: 
- Reduce chunk_size to 512
- Lower search_kwargs["k"] to 2
- Use a smaller embedding model

### Issue: Port 8000 already in use
**Solution**: Change port in `server.py` or kill the process using the port

## 📚 Additional Resources

- [LangChain Documentation](https://docs.langchain.com)
- [Hugging Face Models](https://huggingface.co/models)
- [Chroma Vector Store](https://www.trychroma.com)
- [Flask Documentation](https://flask.palletsprojects.com)

## 🤝 Contributing

Feel free to fork, modify, and improve this project. Areas for enhancement:

- [ ] Persistent chat history (database)
- [ ] Multi-document support
- [ ] User authentication
- [ ] WebSocket support for streaming responses
- [ ] API rate limiting
- [ ] Document summarization
- [ ] Export chat as PDF

## 📄 License

This project is provided as-is for educational and personal use.

---

**Last Updated**: January 2026  
**Version**: 2.0  
**Python**: 3.10+